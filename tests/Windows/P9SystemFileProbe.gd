extends Node

func _ready() -> void:
    _probe.call_deferred()
# QA-only entrypoint copied into a single disposable Windows export.
# It drives the shipped Menu and Main scenes with ordinary mouse events.

var home_body := ""
var visitor := ""
var scenario := ""
var evidence_dir := ""
var failure := ""
var click_count := 0

func _initialize() -> void:
    call_deferred("_probe")

func _require(condition: bool, message: String) -> bool:
    if condition:
        return true
    failure = message
    printerr("P9 FAIL ", scenario, " ", message)
    get_tree().quit(1)
    return false

func _frames(n: int) -> void:
    for i in range(n):
        await get_tree().process_frame

func _children(node: Node) -> Array[Node]:
    var result: Array[Node] = [node]
    for child in node.get_children():
        result.append_array(_children(child))
    return result

func _button(words: Array) -> Button:
    for node in _children(get_tree().current_scene):
        if node is Button and node.is_visible_in_tree() and not node.disabled:
            for word in words:
                if node.text.to_lower().contains(word.to_lower()):
                    return node
    return null

func _labels() -> String:
    var s := ""
    for node in _children(get_tree().current_scene):
        if node is Label and node.is_visible_in_tree():
            s += node.text + "\n"
    return s

func _label(words: Array) -> Label:
    for node in _children(get_tree().current_scene):
        if node is Label and node.is_visible_in_tree():
            var ok := true
            for word in words:
                if not node.text.to_lower().contains(word.to_lower()):
                    ok = false
            if ok:
                return node
    return null

func _inside(control: Control) -> bool:
    return is_instance_valid(control) and get_tree().root.get_visible_rect().encloses(control.get_global_rect())

func _click(button: Button) -> bool:
    if not _require(_inside(button), "button missing or outside viewport"):
        return false
    var where := button.get_global_rect().get_center()
    var motion := InputEventMouseMotion.new()
    motion.position = where
    motion.global_position = where
    Input.parse_input_event(motion)
    await _frames(1)
    for is_pressed in [true, false]:
        var event := InputEventMouseButton.new()
        event.position = where
        event.global_position = where
        event.button_index = MOUSE_BUTTON_LEFT
        event.pressed = is_pressed
        Input.parse_input_event(event)
        await _frames(2)
    click_count += 1
    return true

func _capture(suffix: String = "") -> bool:
    await RenderingServer.frame_post_draw
    var img := get_tree().root.get_texture().get_image()
    if not _require(img != null and not img.is_empty(), "render produced no pixels"):
        return false
    return _require(img.save_png(evidence_dir.path_join(scenario + suffix + ".png")) == OK, "could not save render")

func _probe() -> void:
    var args := OS.get_cmdline_user_args()
    if not _require(args.size() == 6, "missing scenario/profile/evidence/hash/fixture labels"):
        return
    scenario = args[0]
    evidence_dir = args[2]
    home_body = args[4]
    visitor = args[5]
    if not _require(not home_body.is_empty() and not visitor.is_empty() and home_body != visitor, "fixture labels are not canonical"):
        return
    var expected_profile := args[1].replace("\\", "/").to_lower().trim_suffix("/")
    var actual_profile := OS.get_user_data_dir().replace("\\", "/").to_lower().trim_suffix("/")
    if not _require(scenario in ["custom", "corrupt", "stock"] and actual_profile == expected_profile,
            "refuse to use any profile outside the declared disposable user-data directory"):
        return
    var system_matches := (FileAccess.file_exists("user://sistema.json") == (args[3] != "absent"))
    if system_matches and args[3] != "absent":
        system_matches = FileAccess.get_sha256("user://sistema.json").to_lower() == args[3].to_lower()
    if not _require(system_matches, "disposable system bytes do not match before menu interaction"):
        return
    print("P9 PROFILE ", scenario, " exactAppData=true exactSystemBytes=true")
    await _frames(22)
    if not _require(get_tree().current_scene != null and get_tree().current_scene.scene_file_path == "res://Scenes/Menu.tscn",
            "shipped main menu did not open normally"):
        return
    if not await _click(_button(["partida rápida", "partida rapida", "quick start"])):
        return
    await _frames(36)
    if not _require(get_tree().current_scene.scene_file_path == "res://Scenes/Main.tscn", "normal quick start did not open flight"):
        return
    var notice := _labels().to_lower()
    var fallback := notice.contains("se usa el de fabrica")
    if not await _capture("-flight"):
        return
    print("P9 START ", scenario, " flight=true fallback=", fallback)
    if not _require(fallback == (scenario == "corrupt"), "ordinary fallback notice disagrees with the case"):
        return
    if not await _click(_button(["abrir mapa", "open map"])):
        return
    await _frames(15)
    var visible := _labels()
    var map_open := _button(["cerrar mapa", "close map"]) != null
    if not await _capture("-map"):
        return
    print("P9 MAP ", scenario, " open=", map_open, " customHome=", visible.contains(home_body),
        " customBodyButton=", _button([visitor]) != null)
    if not _require(map_open, "stock map open control did not switch to Close map"):
        return
    if scenario == "custom":
        if not _require(visible.contains(home_body), "custom home name missing from actual map HUD"):
            return
        if not await _click(_button([visitor])):
            return
        await _frames(7)
        if not await _click(_button(["fijar destino", "set destination", "set target"])):
            return
        await _frames(12)
        var target := _label(["destino:", visitor])
        if target == null:
            target = _label(["destination:", visitor])
        if not _require(_inside(target), "the selected custom target is missing or clipped in the viewport"):
            return
        if not await _capture():
            return
    else:
        if not _require(not visible.contains(home_body) and _button([visitor]) == null
                and (visible.contains("Tierra") or visible.contains("Earth")), "stock map contaminated or absent"):
            return
        if not await _capture():
            return
    print("P9 PASS ", scenario, " authentic-menu=true stock-controls=", click_count, " isolated-profile=true")
    get_tree().quit(0)
