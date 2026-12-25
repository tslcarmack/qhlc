extends "res://tests/godot/campaign_walk.gd"

# 基类完成首胜、加点和换装；每个阶段均由独立 Godot 进程重读隔离槽。
func _saved() -> Dictionary:
	return JSON.parse_string(FileAccess.get_file_as_string("user://test/rpg-smoke.json"))

func _check(coins: int, stock: int, active: int, pledge: int) -> bool:
	var s := _saved()
	if s.Version != 7 or s.Coins != coins or s.Bag["27007"] != stock or s.Factions.Active != active or s.Factions.Allegiance != pledge:
		_fail("account mismatch " + str(s))
		return false
	return true

func _verify_resume() -> void:
	var args := OS.get_cmdline_user_args()
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("town identity")
		return
	if "--finish" in args:
		if not _check(24, 4, 0, 2) or _find("AreaName").text != "涿郡广场":
			return
		await _visit("TalkOffice")
		if not _find("FactionAction").disabled or _find("FactionAction").text != "已投效":
			_fail("repeated pledge")
			return
		_key(KEY_ESCAPE)
		await _visit("TalkInn")
		if not _find("SubmitOrder").disabled or _saved().Sp != 63:
			_fail("lodging restore")
			return
		print("Factions smoke: PASS finish ", hero_name)
		quit()
		return
	if "--resume" in args:
		if not _check(28, 3, 0, 2) or _find("AreaName").text != "卢龙口":
			return
		if _feet() != Vector2(150, 3090):
			_fail("restart landing")
			return
		await _visit("TalkTrade")
		await _capture("faction-camp")
		if not "花费 16 铜" in _find("TradeSummary").text:
			_fail("camp price")
			return
		_click("SubmitOrder")
		if not _check(12, 4, 0, 2):
			return
		_key(KEY_ESCAPE)
		_click("Challenge")
		await process_frame
		await process_frame
		while not _command("特技"):
			await process_frame
		if not _command("水淹術") or not _command("流寇"):
			_fail("spend energy")
			return
		while not _find("Identity"):
			_command("自動戰鬥")
			await process_frame
		if not _check(32, 4, 0, 2) or not await _travel("涿郡广场"):
			return
		await _visit("TalkInn")
		await _capture("faction-inn")
		_click("SubmitOrder")
		if not _find("SubmitOrder").disabled or not _check(24, 4, 0, 2):
			_fail("inn settlement")
			return
		print("Factions smoke: PASS resume ", hero_name)
		quit()
		return
	await _capture("faction-home")
	if not await _travel("卢龙口"):
		return
	await _visit("TalkTrade")
	await _capture("faction-gate")
	if _find("SubmitOrder").is_visible_in_tree() or not "尚无" in _find("TradeSummary").text:
		_fail("camp gate")
		return
	_key(KEY_ESCAPE)
	if not _focused("TalkTrade") or not await _travel("涿郡广场"):
		return
	await _visit("TalkOffice")
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree() or not _find("Challenge").disabled:
		_fail("town modal")
		return
	_key(KEY_ESCAPE)
	await _visit("TalkInn")
	if not _find("SubmitOrder").disabled:
		_fail("full health charged")
		return
	_key(KEY_ESCAPE)
	await _visit("TalkOffice")
	_click("FactionAction")
	_click("WithdrawOrder")
	_click("FlagShu")
	await _capture("faction-board")
	_click("FactionAction")
	if not _check(20, 5, 2, 0):
		return
	_click("FactionAction")
	if not _check(20, 3, 2, 0) or not _saved().Factions.Ready:
		return
	_click("FactionAction")
	_click("FactionAction")
	await _capture("faction-oath")
	if not _focused("CancelPledge"):
		return
	_key(KEY_ESCAPE)
	if not _focused("FactionAction") or not _check(44, 3, 0, 0):
		return
	_click("FactionAction")
	_click("ConfirmPledge")
	_key(KEY_ESCAPE)
	await _visit("TalkTrade")
	_click("TradeMore")
	await _capture("faction-shop")
	_key(KEY_ESCAPE)
	if not _check(44, 3, 0, 2):
		return
	await _visit("TalkTrade")
	_click("SubmitOrder")
	_click("SellMode")
	_click("SubmitOrder")
	if not _check(28, 3, 0, 2):
		return
	_key(KEY_ESCAPE)
	if not await _travel("卢龙口"):
		return
	print("Factions smoke: PASS start ", hero_name)
	quit()
