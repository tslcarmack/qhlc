extends "res://tests/godot/campaign_walk.gd"

# 三次独立进程：接取与开箱、跨图恢复与交付、结局重读。只读隔离槽检查库存守恒。
func _saved() -> Dictionary:
	return JSON.parse_string(FileAccess.get_file_as_string("user://test/rpg-smoke.json"))

func _verify_resume() -> void:
	var args := OS.get_cmdline_user_args()
	var guard := "--guard" in args
	var route := "guard" if guard else "signal"
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("quest identity")
		return
	var save := _saved()
	if "--finish" in args:
		if save.Beacon.Stage != 3 or save.Beacon.RouteId != route or not save.Beacon.ChestOpened or save.AreaId != 12003:
			_fail("completed state")
			return
		await _approach("TalkNpc")
		if _find("QuestFirst").visible or not ("玉佩" if guard else "古台") in _find("QuestLine").text:
			_fail("duplicate reward or wrong ending")
			return
		_key(KEY_ESCAPE)
		_click("OpenJournal")
		await _capture("quest-log")
		_key(KEY_ESCAPE)
		if not _focused("OpenJournal") or not await _travel("卢龙口"):
			return
		await _approach("InspectChest")
		if _find("QuestFirst").visible or _saved().Bag != save.Bag:
			_fail("duplicate chest")
			return
		print("Quests smoke: PASS finish ", route, " ", hero_name)
		quit()
		return
	if "--resume" in args:
		if _find("AreaName").text != "卢龙口" or save.Beacon.RouteId != route or not save.Beacon.ChestOpened or save.Beacon.Stage != 1:
			_fail("field restore")
			return
		await _walk(Vector2(470, 2850))
		await _approach("TalkNpc")
		await _capture("quest-field-talk")
		if guard:
			if _find("QuestFirst").visible:
				_fail("wrong dialogue branch")
				return
			_key(KEY_ESCAPE)
			_click("Challenge")
			await process_frame
			await process_frame
			while not _find("Identity"):
				_command("自動戰鬥")
				await process_frame
		else:
			_click("QuestFirst")
		if _saved().Beacon.Stage != 2 or not "复命" in _find("QuestObjective").text:
			_fail("not ready")
			return
		if not await _travel("涿郡广场"):
			return
		await _approach("TalkNpc")
		_key(KEY_ESCAPE)
		if _saved().Beacon.Stage != 2:
			_fail("report cancelled")
			return
		await _approach("TalkNpc")
		_click("QuestFirst")
		await _capture("quest-end")
		var end := _saved()
		if end.Beacon.Stage != 3 or end.Bag["27007"] != (11 if guard else 7) or end.Bag["27034"] != (3 if guard else 6):
			_fail("reward counts " + str(end.Bag))
			return
		_key(KEY_ESCAPE)
		print("Quests smoke: PASS resume ", route, " ", hero_name)
		quit()
		return

	await _capture("quest-home")
	_click("OpenJournal")
	if _find("QuestFirst").visible or _find("QuestSecond").visible:
		_fail("journal not read-only")
		return
	_key(KEY_ESCAPE)
	_click("TalkNpc")
	await process_frame
	_key(KEY_ESCAPE)
	var stop := _feet()
	await create_timer(1.2).timeout
	if _feet() != stop or _find("QuestVeil").visible:
		_fail("cancel walk")
		return
	await _approach("TalkNpc")
	if not _focused("CloseQuest") or not _find("Challenge").disabled:
		_fail("modal dialogue")
		return
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree():
		_fail("dialogue input leak")
		return
	await _capture("quest-talk")
	_click("QuestFirst")
	_key(KEY_ESCAPE)
	if not _focused("TalkNpc") or _saved().Beacon.Stage != 0:
		_fail("cancel quest")
		return
	await _approach("TalkNpc")
	_click("QuestFirst" if guard else "QuestSecond")
	await _capture("quest-accept")
	_click("QuestFirst")
	if _saved().Beacon.RouteId != route or not await _travel("卢龙口"):
		_fail("route")
		return
	await _capture("quest-field")
	await _approach("InspectChest")
	await _capture("quest-chest")
	_key(KEY_ESCAPE)
	if _saved().Beacon.ChestOpened or not _focused("InspectChest"):
		_fail("cancel chest")
		return
	await _approach("InspectChest")
	_click("QuestFirst")
	if not _saved().Beacon.ChestOpened or _saved().Bag["27007"] != 7:
		_fail("chest count")
		return
	print("Quests smoke: PASS start ", route, " ", hero_name)
	quit()
