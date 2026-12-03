extends SceneTree
# Read-only decoder for the specific little-endian PackedScene format Godot 4.7.2 emits.
# Source layout: https://github.com/godotengine/godot/blob/ed1daf0bf/core/io/resource_format_binary.cpp#L1975-L2195

func fail(message):
	push_error(message)
	quit(1)


func sha256(data):
	var h = HashingContext.new()
	h.start(HashingContext.HASH_SHA256)
	h.update(data)
	return h.finish().hex_encode().to_upper()


func unpack(body):
	var magic = body.slice(0, 4).get_string_from_ascii()
	if magic == "RSRC":
		return {"body": body, "start": 4, "format": magic}
	if magic != "RSCC" or body.size() < 24 or body.slice(body.size() - 4).get_string_from_ascii() != "RSCC":
		return {}
	var mode = body.decode_u32(4)
	var block_size = body.decode_u32(8)
	var total = body.decode_u32(12)
	if mode != FileAccess.COMPRESSION_ZSTD or block_size < 1 or total < 1 or total > 1048576:
		return {}
	@warning_ignore("integer_division")
	var count = total / block_size + 1
	var offset = 16 + 4 * count
	if offset > body.size() - 4:
		return {}
	var plain = PackedByteArray()
	for i in range(count):
		var compressed = body.decode_u32(16 + i * 4)
		if compressed < 1 or offset + compressed > body.size() - 4:
			return {}
		var need = block_size if i < count - 1 else total % block_size
		if need > 0:
			var part = body.slice(offset, offset + compressed).decompress(need, mode)
			if part.size() != need:
				return {}
			plain.append_array(part)
		offset += compressed
	if offset != body.size() - 4 or plain.size() != total:
		return {}
	return {"body": plain, "start": 0, "format": magic}


func text_at(data, offset):
	if offset + 4 > data.size():
		return {}
	var size = data.decode_u32(offset)
	var p = offset + 4
	if size < 1 or size > 8192 or p + size > data.size() or data[p + size - 1] != 0:
		return {}
	return {"text": data.slice(p, p + size - 1).get_string_from_utf8(), "next": p + size}


func decode_scene(raw):
	var unpacked = unpack(raw)
	if unpacked.is_empty():
		return {}
	var data = unpacked.body
	var p = unpacked.start
	if data.size() < p + 60 or data.slice(data.size() - 4).get_string_from_ascii() != "RSRC":
		return {}
	if data.decode_u32(p) != 0 or data.decode_u32(p + 4) != 0 or data.decode_u32(p + 8) != 4 or data.decode_u32(p + 12) != 7 or data.decode_u32(p + 16) != 6:
		return {}
	var kind = text_at(data, p + 20)
	if kind.is_empty() or kind.text != "PackedScene":
		return {}
	p = kind.next
	if p + 68 > data.size() or data.decode_u64(p) != 0 or data.decode_u32(p + 8) != 3:
		return {}
	p += 12
	var fields = [{"at": p, "kind": "scene-root-uid", "ref": "", "raw_uid": data.slice(p, p + 8).hex_encode()}]
	p += 8
	for i in range(11):
		if data.decode_u32(p) != 0:
			return {}
		p += 4
	var count = data.decode_u32(p)
	p += 4
	var strings = []
	if count > 4096:
		return {}
	for i in range(count):
		var item = text_at(data, p)
		if item.is_empty():
			return {}
		strings.append(item.text)
		p = item.next
	if p + 4 > data.size():
		return {}
	count = data.decode_u32(p)
	p += 4
	if count < 1 or count > 128:
		return {}
	for i in range(count):
		var type = text_at(data, p)
		if type.is_empty():
			return {}
		var loc = text_at(data, type.next)
		if loc.is_empty() or loc.next + 8 > data.size() or not loc.text.begins_with("res://"):
			return {}
		p = loc.next
		fields.append({"at": p, "kind": "external-uid", "ref": loc.text, "raw_uid": data.slice(p, p + 8).hex_encode()})
		p += 8

	if p + 4 > data.size():
		return {}
	count = data.decode_u32(p)
	p += 4
	if count < 1 or count > 128:
		return {}
	var offsets = []
	for i in range(count):
		var internal = text_at(data, p)
		if internal.is_empty() or internal.next + 8 > data.size():
			return {}
		p = internal.next
		offsets.append(data.decode_u64(p))
		p += 8
	for offset in offsets:
		if offset < p or offset >= data.size() - 4:
			return {}
	# This specific layout has a single internal resource, the root PackedScene.
	# Follow its table offset and validate the stored _bundled Dictionary property.
	if offsets.size() != 1:
		return {}
	var packed = text_at(data, offsets[0])
	if packed.is_empty() or packed.text != "PackedScene" or packed.next + 16 > data.size() - 4:
		return {}
	p = packed.next
	var properties = data.decode_u32(p)
	var property_name = data.decode_u32(p + 4)
	if properties != 1 or property_name >= strings.size() or strings[property_name] != "_bundled":
		return {}
	if data.decode_u32(p + 8) != 26 or data.decode_u32(p + 12) < 1:
		return {}

	# Locate the unique typed STRING "node_ids" key in that property, followed
	# by one PACKED_INT32_ARRAY element. Offsets are of the decoded payload.
	var node_fields = []
	for at in range(p + 16, data.size() - 4 - 28):
		if data.decode_u32(at) != 5 or data.decode_u32(at + 4) != 9:
			continue
		if data.slice(at + 8, at + 16).get_string_from_ascii() != "node_ids" or data[at + 16] != 0:
			continue
		if data.decode_u32(at + 17) != 32 or data.decode_u32(at + 21) != 1:
			return {}
		var value_at = at + 25
		var node_id = data.decode_s32(value_at)
		if node_id <= 0:
			return {}
		node_fields.append({"at": value_at, "length": 4, "value": node_id})
	if node_fields.size() != 1:
		return {}
	return {"body": data, "format": unpacked.format, "uid_fields": fields, "node_ids": node_fields[0]}


func entry_bytes(file, entry):
	var at = int(entry.offset)
	var size = int(entry.bytes)
	if at < 0 or size < 1 or size > 1048576 or at + size > file.get_length():
		return PackedByteArray()
	file.seek(at)
	var result = file.get_buffer(size)
	return result if sha256(result) == entry.sha256 else PackedByteArray()


func _initialize():
	var args = OS.get_cmdline_user_args()
	if args.size() != 5:
		fail("C24 SCN wants pack A/B, verified inventories A/B, and JSON output")
		return
	var a = FileAccess.open(args[0], FileAccess.READ)
	var b = FileAccess.open(args[1], FileAccess.READ)
	var ma = JSON.parse_string(FileAccess.get_file_as_string(args[2]))
	var mb = JSON.parse_string(FileAccess.get_file_as_string(args[3]))
	if a == null or b == null or not ma is Dictionary or not mb is Dictionary:
		fail("C24 SCN inputs not readable")
		return
	var results = []
	for key in ma.pack.entries:
		if not key.ends_with(".scn") or not key.begins_with(".godot/exported/"):
			continue
		if not mb.pack.entries.has(key):
			fail("C24 SCN changed path " + key)
			return
		var ea = ma.pack.entries[key]
		var eb = mb.pack.entries[key]
		var da = decode_scene(entry_bytes(a, ea))
		var db = decode_scene(entry_bytes(b, eb))
		if da.is_empty() or db.is_empty():
			fail("C24 SCN format not verified for " + key)
			return
		var uid_slots = {}
		var comparable = da.body.size() == db.body.size() and da.uid_fields.size() == db.uid_fields.size()
		if comparable:
			for i in range(da.uid_fields.size()):
				var fa = da.uid_fields[i]
				var fb = db.uid_fields[i]
				if fa.at != fb.at or fa.kind != fb.kind or fa.ref != fb.ref:
					comparable = false
					break
				for off in range(fa.at, fa.at + 8):
					uid_slots[off] = fa.kind
		var root = 0
		var external = 0
		var other = 0
		var node_id_diffs = 0
		var differing_offsets = []
		comparable = comparable and da.node_ids.at == db.node_ids.at
		if comparable:
			for i in range(da.body.size()):
				if da.body[i] == db.body[i]:
					continue
				differing_offsets.append(i)
				if i >= da.node_ids.at and i < da.node_ids.at + da.node_ids.length:
					node_id_diffs += 1
					continue
				match uid_slots.get(i, ""):
					"scene-root-uid": root += 1
					"external-uid": external += 1
					_: other += 1
		var result = {"path": key, "format_a": da.format, "format_b": db.format,
			"raw_a": ea.sha256, "raw_b": eb.sha256, "decoded_a": sha256(da.body), "decoded_b": sha256(db.body),
			"comparable": comparable, "root_uid_byte_diffs": root, "external_uid_byte_diffs": external,
			"other_byte_diffs": other if comparable else null, "uid_a": da.uid_fields, "uid_b": db.uid_fields,
			"node_id_byte_diffs": node_id_diffs if comparable else null, "node_id_a": da.node_ids, "node_id_b": db.node_ids,
			"differing_offsets": differing_offsets,
			"only_node_id_differs": comparable and node_id_diffs > 0 and root == 0 and external == 0 and other == 0}
		print("C24 SCN ", JSON.stringify(result))
		results.append(result)
	if results.size() != 4:
		fail("C24 SCN expected four exported scenes, got " + str(results.size()))
		return
	var report = FileAccess.open(args[4], FileAccess.WRITE)
	if report == null:
		fail("C24 SCN report could not be saved")
		return
	report.store_string(JSON.stringify(results, "\t"))
	report.close()
	print("C24 SCN OK scenes=4")
	quit(0)
