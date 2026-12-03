extends Node

const NOTICE := "Paracaidas 2x1: Desplegar paracaidas."
const PATHS := {"menu":"res://Scenes/Menu.tscn","editor":"res://Scenes/Editor.tscn","hud":"res://Scenes/Main.tscn"}
var frames: Array[Dictionary] = []

func _ready() -> void:
	_run.call_deferred()

func _run() -> void:
	if DisplayServer.get_name() == "headless":
		_fail("headless no es evidencia visual")
		return
	var args := OS.get_cmdline_user_args()
	if args.size() != 4 or not PATHS.has(args[0]):
		_fail("argumentos inválidos")
		return
	var kind := args[0]
	var dim := Vector2i(int(args[1]), int(args[2]))
	if dim != Vector2i(1280,720) and dim != Vector2i(1920,1080):
		_fail("tamaño no previsto")
		return
	var viewport := SubViewport.new()
	viewport.size = dim
	viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	add_child(viewport)
	var present := TextureRect.new()
	present.texture = viewport.get_texture()
	present.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	present.size = Vector2(64,36)
	add_child(present)
	var packed := ResourceLoader.load(PATHS[kind]) as PackedScene
	if packed == null:
		_fail("falta la escena original")
		return
	var scene := packed.instantiate()
	viewport.add_child(scene)
	for i in range(4):
		await get_tree().process_frame
	if kind == "hud" and not _notice(scene):
		_fail("no se pudo invocar la etiqueta original del HUD")
		return
	await get_tree().process_frame
	await RenderingServer.frame_post_draw
	await get_tree().process_frame
	await RenderingServer.frame_post_draw
	var actual := viewport.get_visible_rect()
	var image := viewport.get_texture().get_image()
	if image == null or image.is_empty() or image.get_size() != dim or actual.size != Vector2(dim):
		_fail("textura o viewport no coincide con los píxeles solicitados")
		return
	var colors := {}
	for y in range(8,dim.y,13):
		for x in range(8,dim.x,13):
			colors[image.get_pixel(x,y).to_rgba32()] = true
	if colors.size() < 12:
		_fail("la textura no acredita contenido de juego renderizado")
		return
	_collect(scene, actual)
	var labels := 0
	var notice: Dictionary = {}
	var clipped: Array[Dictionary] = []
	for row in frames:
		if row.has("text") and row["text"] != "":
			labels += 1
			if row["text"] == NOTICE:
				notice = row
			if not row["inside"] or row.get("clips_text",false):
				clipped.append(row)
	if labels < 2 or (kind == "hud" and notice.is_empty()):
		_fail("faltan controles originales visibles")
		return
	var output := args[3]
	if image.save_png(output + ".png") != OK:
		_fail("PNG no guardado")
		return
	var file := FileAccess.open(output + ".json", FileAccess.WRITE)
	if file == null:
		_fail("JSON no guardado")
		return
	file.store_string(JSON.stringify({"scene":kind,"width":dim.x,"height":dim.y,"display":DisplayServer.get_name(),
		"native_texture":true,"physical_display_acceptance":false,"palette_sample":colors.size(),
		"visible_text_controls":labels,"notice":notice,"possible_clipping":clipped,"controls":frames}, "  "))
	file.close()
	print("UI61 RENDER_OK ", kind, " ", dim.x, "x",dim.y," colors=",colors.size()," labels=",labels," possible_clipping=",clipped.size())
	get_tree().quit(0)

func _notice(node: Node) -> bool:
	for method in ["ShowMessage","show_message"]:
		if node.has_method(method):
			node.call(method,NOTICE)
			return true
	for child in node.get_children():
		if _notice(child):
			return true
	return false

func _collect(node: Node, viewport: Rect2) -> void:
	if node is Control and node.is_visible_in_tree():
		var rect: Rect2 = node.get_global_rect()
		var row := {"type":node.get_class(),"x":rect.position.x,"y":rect.position.y,"w":rect.size.x,"h":rect.size.y,
			"inside":viewport.encloses(rect)}
		if node is Label or node is Button:
			row["text"] = node.text
			if node is Label:
				row["min_w"] = node.get_minimum_size().x
				row["min_h"] = node.get_minimum_size().y
				row["lines"] = node.get_line_count()
				row["visible_lines"] = node.get_visible_line_count()
				row["clips_text"] = node.get_visible_line_count() < node.get_line_count() or (node.clip_text and node.get_minimum_size().x > rect.size.x)
		frames.append(row)
	for child in node.get_children():
		_collect(child, viewport)

func _fail(reason: String) -> void:
	print("UI61 NO_MEDIDO ",reason)
	get_tree().quit(2)
