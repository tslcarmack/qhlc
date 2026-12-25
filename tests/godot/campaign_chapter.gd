extends "res://tests/godot/campaign_quests.gd"

# 继承烽火复命后的隔离存档，跨进程验证寻人、领奖与入册，不修改存档和坐标。
func _verify_resume() -> void:
	var args := OS.get_cmdline_user_args()
	var lamp := "--lamp" in args
	var route := "lamp" if lamp else "rope"
	var save := _saved()
	if not hero_name in _find("Identity").text or save.Version != 7 or save.Beacon.Stage != 3 or _find("QuestVeil").visible:
		_fail("chapter resume")
		return
	if "--after" in args:
		await _approach("TalkXun")
		if save.Chapter != (8 if lamp else 9) or save.Companions.count(14096.0) != 1 or _find("QuestFirst").visible or _saved() != save:
			_fail("duplicate reward or invite")
			return
		print("Chapter smoke: PASS after ", route, " ", hero_name)
		quit()
		return
	if "--report" in args:
		await _approach("TalkXun")
		if save.Chapter != (6 if lamp else 7) or not ("光" if lamp else "缰绳") in _find("QuestLine").text:
			_fail("wrong outcome")
			return
		_click("QuestFirst")
		await _capture("chapter-report")
		_key(KEY_ESCAPE)
		if _saved() != save:
			_fail("cancelled report")
			return
		await _approach("TalkXun")
		_click("QuestFirst")
		_click("QuestFirst")
		var end := _saved()
		if end.Level < 6 or end.Coins != save.Coins or end.Companions != save.Companions or _find("QuestFirst").text != "邀她同行":
			_fail("reward or invite")
			return
		_key(KEY_ESCAPE)
		await _approach("TalkXun")
		_click("QuestFirst")
		if not 14096.0 in _saved().Companions or _saved().Deployed != save.Deployed or _saved().Experience != end.Experience:
			_fail("reserve")
			return
		print("Chapter smoke: PASS report ", route, " ", hero_name)
		quit()
		return
	await _approach("TalkXun")
	await _capture("chapter-xun")
	_click("QuestFirst")
	_key(KEY_ESCAPE)
	if _saved() != save or not _focused("TalkXun"):
		_fail("cancelled search")
		return
	await _approach("TalkXun")
	_click("QuestFirst")
	_click("QuestFirst")
	if not await _travel("卢龙口"):
		return
	if _find("TalkChild").is_visible_in_tree():
		_fail("child too early")
		return
	await _approach("TalkNpc")
	_click("QuestFirst")
	await _walk(Vector2(470, 2850))
	await _capture("chapter-pass")
	await _approach("TalkChild")
	await _capture("chapter-well")
	_key(KEY_ESCAPE)
	if _saved().Chapter != 3:
		_fail("cancelled branch")
		return
	await _approach("TalkChild")
	# 逃跑有概率失败，持续尝试到撤离或败北，两种结果都不应锁死借绳分支。
	if not lamp:
		_click("QuestFirst")
		await process_frame
		await process_frame
		while not _find("Identity"):
			_command("逃跑")
			await process_frame
		if _saved().Chapter != 3 or not _find("TalkChild").is_visible_in_tree():
			_fail("lost child after retreat")
			return
		await _approach("TalkChild")
	if lamp:
		_click("QuestFirst")
		await process_frame
		await process_frame
		while not _find("Identity"):
			_command("自動戰鬥")
			await process_frame
	else:
		_click("QuestSecond")
		await _walk(Vector2(470, 2850))
		await _approach("TalkNpc")
		_click("QuestFirst")
		await _walk(Vector2(470, 2850))
		await _approach("TalkChild")
		_click("QuestFirst")
	if _saved().Chapter != (6 if lamp else 7) or _find("TalkChild").is_visible_in_tree():
		_fail("rescue outcome")
		return
	if not await _travel("涿郡广场"):
		return
	print("Chapter smoke: PASS search ", route, " ", hero_name)
	quit()
