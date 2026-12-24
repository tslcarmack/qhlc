extends "res://tests/godot/campaign_smoke.gd"

# 复用建角、首胜与重登，再验证地图草稿及跨进程后的实际战斗配招。
func _scenario_timeout() -> float:
	return 150

func _verify_resume() -> void:
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("skills identity")
		return
	if not "--resume" in OS.get_cmdline_user_args():
		await _train_until(4)
	_click("OpenSkills")
	if not _focused("Art12001") or not _find("Challenge").disabled:
		_fail("skill modal")
		return
	if "--resume" in OS.get_cmdline_user_args():
		await _verify_cast()
		return
	for element in ["Earth", "Water", "Wind"]:
		_click("Branch" + element)
		if not _find("StudyArt").disabled or not "结识" in _find("StudyNotice").text:
			_fail("cross element lock")
			return
		await _capture("skills-" + element)
	_click("BranchFire")
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree():
		_fail("leaked input")
		return
	_click("Art12004")
	if not _find("StudyArt").disabled or not "前置" in _find("StudyNotice").text:
		_fail("missing prerequisite")
		return
	_click("Art12002")
	await _capture("skills")
	_click("StudyArt")
	if not "0" in _find("SkillPoints").text or _find("ArtSlot1").text != "烈火":
		_fail("preview skill")
		return
	_click("ResetArts")
	if not _focused("KeepArts"):
		return
	await _capture("skills-reset")
	_key(KEY_ESCAPE)
	if not _focused("ResetArts") or _find("ArtSlot1").text != "烈火":
		_fail("reset cancel")
		return
	_key(KEY_ESCAPE)
	if not _focused("OpenSkills"):
		return
	_click("OpenSkills")
	if not _find("CommitArts").disabled or not "3" in _find("SkillPoints").text:
		_fail("discard")
		return
	_click("StudyArt")
	if not "气力 9" in _find("ArtInfo").text:
		_fail("unexpected rank discount")
		return
	_click("ResetArts")
	_click("ClearArts")
	_click("Art12002")
	_click("StudyArt")
	_click("ArtSlot0")
	_click("ToggleArt")
	if _find("ArtSlot0").text != "烈火":
		_fail("loadout edit")
		return
	_click("CommitArts")
	if not _focused("OpenSkills"):
		return
	print("Skills smoke: PASS journey ", hero_name)
	quit()

func _verify_cast() -> void:
	if _find("ArtSlot0").text != "烈火" or not "0" in _find("SkillPoints").text:
		_fail("skills restart")
		return
	_click("CloseSkills")
	_click("Challenge")
	await process_frame
	await process_frame
	while not _command("特技"):
		await process_frame
	var skills := _find("Commands").get_children().filter(func(b): return b.has_meta("skill_id"))
	if skills.size() != 1 or skills[0].get_meta("skill_id") != 12002 or not _command("烈火 12") or not _command("流寇"):
		_fail("cast loadout")
		return
	while not _find("Identity"):
		_command("自動戰鬥")
		await process_frame
	_click("OpenSkills")
	_click("ResetArts")
	_click("ClearArts")
	_click("CommitArts")
	_click("OpenSkills")
	if _find("ArtSlot0").text != "縱火術" or not "3" in _find("SkillPoints").text:
		_fail("refund")
		return
	print("Skills smoke: PASS restart ", hero_name)
	quit()
