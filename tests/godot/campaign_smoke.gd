extends SceneTree

# 只允许 Debug 与隔离槽，不能让自动测试替换正式旅程。
var main: Node
var hero_name := "云岫长歌"

func _initialize() -> void:
	if not OS.is_debug_build() or not "--rpg-smoke" in OS.get_cmdline_user_args():
		push_error("Campaign smoke requires Debug and --rpg-smoke")
		quit(1)
		return
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--probe="):
			hero_name += arg.trim_prefix("--probe=")
	_run.call_deferred()
	create_timer(_scenario_timeout()).timeout.connect(func(): _fail("timeout"))

func _scenario_timeout() -> float:
	return 65

func _fail(reason: String) -> void:
	push_error("Campaign smoke: " + reason)
	quit(1)

func _find(id: String) -> Node:
	return main.find_child(id, true, false)

# 让视口执行命中测试、焦点转移与事件消费，不直接调用地图和标题按钮的信号。
func _tap(pos: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = pos
	root.push_input(motion, true)
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.position = pos
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		root.push_input(event, true)

func _key(code: Key, unicode := 0) -> void:
	for down in [true, false]:
		var event := InputEventKey.new()
		event.keycode = code
		event.unicode = unicode
		event.pressed = down
		root.push_input(event, true)

func _click(id: String, vertical := 0.5) -> void:
	var button := _find(id) as Button
	if button == null or not button.is_visible_in_tree() or button.disabled:
		_fail("unavailable: " + id)
		return
	_tap(button.get_global_transform_with_canvas() * (button.size * Vector2(0.5, vertical)))

func _focused(id: String) -> bool:
	var owner := root.gui_get_focus_owner()
	if owner != null and owner == _find(id):
		return true
	_fail("expected focus %s, got %s" % [id, owner])
	return false

func _capture(id: String) -> void:
	if "--inspect-ui" not in OS.get_cmdline_user_args():
		return
	await create_timer(0.25).timeout
	await RenderingServer.frame_post_draw
	var image := root.get_texture().get_image()
	if image.save_png("res://.godot/campaign-" + id + ".png") != OK:
		_fail("capture " + id)

func _command(prefix: String) -> bool:
	var buttons := _find("Commands")
	if not buttons:
		return false
	for b in buttons.get_children():
		if b is Button and not b.disabled and b.text.begins_with(prefix):
			b.pressed.emit()
			return true
	return false

func _run() -> void:
	# 无窗口驱动可能忽略 --resolution 并返回 64×64，必须按游戏画布做命中测试。
	if DisplayServer.get_name() == "headless":
		root.size = Vector2i(800, 600)
	main = load("res://scenes/core/Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	if DisplayServer.get_name() == "headless":
		root.notify_mouse_entered()
	if root.get_visible_rect().size.x < 800 or root.get_visible_rect().size.y < 600:
		_fail("viewport too small: " + str(root.get_visible_rect()))
		return
	if "--resume" in OS.get_cmdline_user_args():
		_click("ContinueJourney")
		await process_frame
		await process_frame
		_verify_resume()
		return
	var choice := "Fire"
	var skills := {"Earth":10001, "Fire":12001, "Water":11001, "Wind":13001}
	for element in skills:
		if "--" + element in OS.get_cmdline_user_args():
			choice = element
	await _capture("title")
	_click("NewJourney")
	if not _focused("HeroName"):
		return
	_key(KEY_ESCAPE)
	if not _focused("NewJourney"):
		return
	_key(KEY_ENTER)
	if not _focused("HeroName"):
		return
	_click("Choose" + choice)
	var ability: String = _find("StarterSkill").text
	_find("HeroName").text = "   "
	_click("BeginJourney")
	if not _focused("HeroName") or _find("Overwrite").visible or not _find("JourneyFeedback").visible:
		_fail("invalid name must stay in book")
		return
	var name_field := _find("HeroName") as LineEdit
	for i in hero_name.length():
		_key(KEY_NONE, hero_name.unicode_at(i))
	await process_frame
	if name_field.text != hero_name or _find("JourneyFeedback").visible:
		_fail("corrected name: [%s], feedback=%s" % [name_field.text, _find("JourneyFeedback").visible])
		return
	await _capture("start")
	_click("BeginJourney")
	var dialog := _find("Overwrite") as Control
	if dialog.visible:
		if not _focused("CancelReplace"):
			return
		_key(KEY_ESCAPE)
		if not _focused("BeginJourney") or _find("HeroName").text != hero_name or _find("StarterSkill").text != ability:
			_fail("cancel overwrite lost selection")
			return
		_click("BeginJourney")
		_click("ReplaceJourney")
	await process_frame
	await process_frame
	if not _find("Identity") or not "等级 1" in _find("Identity").text:
		_fail("creation failed")
		return
	if not _find("QuestVeil").visible or not "闭馆" in _find("QuestLine").text or not _find("Challenge").disabled:
		_fail("opening did not lock the map")
		return
	if "--chapter" in OS.get_cmdline_user_args():
		await _capture("opening")
		for page in 6:
			_click("QuestFirst")
	else:
		_click("CloseQuest")
	if _find("QuestVeil").visible:
		_fail("opening did not finish")
		return
	await _capture("map")
	_key(KEY_C)
	if not _focused("CloseGrowth") or not _find("Plus0").disabled:
		_fail("growth before first win")
		return
	_key(KEY_ESCAPE)
	if not _focused("OpenGrowth"):
		return
	_click("Challenge")
	await process_frame
	await process_frame
	while not _command("特技"):
		await process_frame
	var selected := false
	for button in _find("Commands").get_children():
		if button.has_meta("skill_id"):
			if button.get_meta("skill_id") != skills[choice] or button.disabled:
				_fail("wrong starter skill")
				return
			selected = true
			button.pressed.emit()
			break
	if not selected or not _command("流寇"):
		_fail("missing target")
		return
	while not _find("Identity"):
		_command("自動戰鬥")
		await process_frame
	if not "等级 2" in _find("Identity").text:
		_fail("reward")
		return
	_click("OpenGrowth", 0.85)
	if not _focused("Plus0"):
		return
	if _find("Summary").visible or not _find("Challenge").disabled:
		_fail("growth modal leaked input")
		return
	_click("Plus0")
	_click("Plus0")
	_click("Plus1")
	if not _focused("Minus1") or not _find("Plus0").disabled:
		_fail("spent last point")
		return
	_key(KEY_ENTER)
	if not _focused("Plus1") or not _find("Minus1").disabled:
		_fail("undo last point")
		return
	_click("ResetPoints")
	if not _find("CommitPoints").disabled or not "属性点  3" in _find("Points").text:
		_fail("preview spent points")
		return
	_click("Plus0")
	_key(KEY_ESCAPE)
	if not _focused("OpenGrowth"):
		return
	_key(KEY_ENTER)
	if not _find("CommitPoints").disabled:
		_fail("cancel retained draft")
		return
	_click("Plus0")
	_click("Plus2")
	await _capture("growth")
	_click("CommitPoints")
	if _find("Stat0").text != "23":
		_fail("committed strength")
		return
	_click("CloseGrowth")
	if not _focused("OpenGrowth"):
		return
	_click("OpenEquip")
	await process_frame
	var equip := _find("SkinWindow") as Control
	if equip == null or not equip.visible or not _find("OpenGrowth").disabled:
		_fail("equipment missing")
		return
	var list := _find("CandidateList") as ItemList
	if list.item_count < 1:
		_fail("no starter weapon")
		return
	var chosen: int = list.get_item_metadata(0)
	if not _focused("Slot_Weapon"):
		return
	_tap(list.get_global_transform_with_canvas() * list.get_item_rect(0).get_center())
	if _find("Slot_Weapon").get_meta("item_id") != chosen:
		_fail("equip selection")
		return
	await _capture("equip")
	_key(KEY_ESCAPE)
	if not _focused("OpenEquip"):
		return
	_click("SaveJourney")
	if _find("Notice").text != "已保存旅程":
		_fail("manual save")
		return
	_click("BackToTitle")
	await process_frame
	await process_frame
	_click("ContinueJourney")
	await process_frame
	await process_frame
	_verify_resume()

# 用真实讨伐达到原表的研习或招募门槛，不改存档或直接赋予点数。
func _train_until(level: int) -> void:
	for attempt in 30:
		if _find("Identity").text.ends_with("等级 " + str(level)):
			return
		_click("Challenge")
		await process_frame
		await process_frame
		while not _find("Identity"):
			_command("自動戰鬥")
			await process_frame
	_fail("training stalled at " + _find("Identity").text)

func _verify_resume() -> void:
	if not _find("Identity") or not hero_name in _find("Identity").text or not "等级 2" in _find("Identity").text:
		_fail("resume identity")
		return
	_click("OpenGrowth")
	if not _focused("Plus0"):
		return
	if not "属性点  1" in _find("Points").text or not "铜钱 20" in _find("GrowthSummary").text or int(_find("Stat0").text) < 23:
		_fail("resume stats")
		return
	_click("CloseGrowth")
	_click("OpenEquip")
	if _find("Slot_Weapon").get_meta("item_id") <= 0:
		_fail("resume weapon")
		return
	_click("CloseButton")
	if not _focused("OpenEquip"):
		return
	print("Campaign smoke: PASS ", _find("Identity").text, " ", _find("GrowthSummary").text)
	quit()
