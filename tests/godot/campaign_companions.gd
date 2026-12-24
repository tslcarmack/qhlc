extends "res://tests/godot/campaign_smoke.gd"

# 水系主角到六级后招募荀采、宋勇，再用原表初学费用学习风系技能。
func _scenario_timeout() -> float:
	return 300

func _verify_resume() -> void:
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("companion identity")
		return
	if not "--resume" in OS.get_cmdline_user_args():
		await _train_until(6)
	_click("OpenOfficers")
	# 等待滚动容器排好首帧，再按实际按钮坐标注入点击。
	await process_frame
	await process_frame
	if "--resume" in OS.get_cmdline_user_args():
		if not "宋勇" in _find("OfficerSlot0").text or not "荀采" in _find("OfficerSlot1").text:
			_fail("formation restart")
			return
		_click("Officer14123")
		_key(KEY_ESCAPE)
		_click("OpenSkills")
		if not "御風" in _find("ArtSlot1").text or not "3" in _find("SkillPoints").text:
			_fail("cross study restart")
			return
		print("Companions smoke: PASS restart ", hero_name)
		quit()
		return
	if not _focused("Officer14096") or not _find("Challenge").disabled:
		_fail("officer modal")
		return
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree():
		_fail("officer input leak")
		return
	_click("Officer14123")
	if not _find("OfficerAction").disabled:
		_fail("level gate")
		return
	_click("Officer14096")
	await _capture("officers-invite")
	if not _focused("Officer14096"):
		return
	_click("OfficerAction")
	_click("OfficerAction")
	if not "同袍" in _find("Bond").text:
		_fail("bond preview")
		return
	_key(KEY_ESCAPE)
	if not _focused("OpenOfficers"):
		return
	_click("OpenOfficers")
	if not _find("OfficerSlot0").disabled or not "候补" in _find("Officer14096").text:
		_fail("discard deployment")
		return
	_click("Officer14106")
	await _capture("officers-duel")
	_click("OfficerAction")
	await process_frame
	await process_frame
	for i in 2:
		while not _command("留手"):
			await process_frame
	while not _command("招降"):
		await process_frame
	await _capture("officers-capture")
	_key(KEY_ESCAPE)
	if not _command("招降") or not _command("确认招降"):
		_fail("cancel capture")
		return
	while not _find("Identity"):
		await process_frame
	_click("OpenOfficers")
	await process_frame
	await process_frame
	if not _focused("Officer14106"):
		return
	_click("OfficerAction")
	_click("Officer14096")
	_click("OfficerAction")
	_click("OfficerEarlier")
	if not "荀采" in _find("OfficerSlot0").text:
		_fail("reorder")
		return
	_click("OfficerLater")
	await _capture("officers")
	_click("CommitOfficers")
	_click("Challenge")
	await process_frame
	await process_frame
	while not ("荀采" in _find("Turn").text and _command("特技")):
		_command("防禦")
		await process_frame
	await _capture("officers-battle")
	if not "荀采" in _find("Turn").text or not _command("冰劍") or not _command("流寇"):
		_fail("companion cast")
		return
	while not _find("Identity"):
		_command("自動戰鬥")
		await process_frame
	_click("OpenSkills")
	_click("BranchWind")
	_click("StudyArt")
	_click("CommitArts")
	_click("BackToTitle")
	await process_frame
	await process_frame
	if not _find("ContinueJourney"):
		_fail("officer save")
		return
	print("Companions smoke: PASS journey ", hero_name)
	quit()
