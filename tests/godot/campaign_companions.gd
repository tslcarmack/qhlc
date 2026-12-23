extends "res://tests/godot/campaign_smoke.gd"

# 水系主角先结识同系简雍，再单挑地系周仓；队伍出战后用第二点学习跨系技能。
func _verify_resume() -> void:
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("companion identity")
		return
	_click("OpenOfficers")
	# 等待滚动容器排好首帧，再按实际按钮坐标注入点击。
	await process_frame
	await process_frame
	if "--resume" in OS.get_cmdline_user_args():
		if not "周仓" in _find("OfficerSlot0").text or not "简雍" in _find("OfficerSlot1").text:
			_fail("formation restart")
			return
		_click("Officer10011")
		_key(KEY_ESCAPE)
		_click("OpenSkills")
		if not "落石" in _find("ArtSlot1").text or not "0" in _find("SkillPoints").text:
			_fail("cross study restart")
			return
		print("Companions smoke: PASS restart ", hero_name)
		quit()
		return
	if not _focused("Officer12039") or not _find("Challenge").disabled:
		_fail("officer modal")
		return
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree():
		_fail("officer input leak")
		return
	_click("Officer10011")
	if not _find("OfficerAction").disabled:
		_fail("level gate")
		return
	_click("Officer12039")
	await _capture("officers-invite")
	if not _focused("Officer12039"):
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
	if not _find("OfficerSlot0").disabled or not "候补" in _find("Officer12039").text:
		_fail("discard deployment")
		return
	_click("Officer12011")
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
	if not _focused("Officer12011"):
		return
	_click("OfficerAction")
	_click("Officer12039")
	_click("OfficerAction")
	_click("OfficerEarlier")
	if not "简雍" in _find("OfficerSlot0").text:
		_fail("reorder")
		return
	_click("OfficerLater")
	await _capture("officers")
	_click("CommitOfficers")
	_click("Challenge")
	await process_frame
	await process_frame
	while not _command("特技"):
		await process_frame
	await _capture("officers-battle")
	if not "简雍" in _find("Turn").text or not _command("水淹術") or not _command("流寇"):
		_fail("companion cast")
		return
	while not _find("Identity"):
		_command("自動戰鬥")
		await process_frame
	_click("OpenSkills")
	_click("BranchEarth")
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
