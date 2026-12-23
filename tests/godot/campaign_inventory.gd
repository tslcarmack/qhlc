extends "res://tests/godot/campaign_smoke.gd"

# 沿用四系建角、首胜与武备回归路径，在其重登后检查 P02 独立场景。
func _verify_resume() -> void:
	if not _find("Identity") or not hero_name in _find("Identity").text:
		_fail("inventory resume identity")
		return
	if "--resume" in OS.get_cmdline_user_args():
		_click("OpenBag")
		if not "×3" in _find("BagTitle").text:
			_fail("inventory count after restart")
			return
		_click("CloseBag")
		print("Inventory smoke: PASS restart ", hero_name)
		quit()
		return
	_click("OpenBag")
	await process_frame
	if not _focused("BagItems") or not _find("Challenge").disabled:
		_fail("bag focus")
		return
	var medicines := _find("BagItems") as ItemList
	for i in medicines.item_count:
		if not medicines.get_item_icon(i) is ImageTexture:
			_fail("missing archive icon")
			return
	if not _find("ApplyItem").disabled or not "×5" in _find("BagTitle").text:
		_fail("full health use")
		return
	_key(KEY_C)
	if _find("GrowthPanel").is_visible_in_tree():
		_fail("modal crossover")
		return
	_click("BagGear")
	await process_frame
	var items := _find("BagItems") as ItemList
	if items.item_count < 1 or not "已穿戴" in _find("BagDetail").text:
		_fail("comparison")
		return
	var first: int = items.get_item_metadata(0)
	await _capture("gear")
	_key(KEY_ESCAPE)
	if not _focused("OpenBag"):
		return
	_click("OpenEquip")
	var weapon: int = _find("Slot_Weapon").get_meta("item_id")
	_click("CloseButton")
	_click("OpenBag")
	_click("BagGear")
	await process_frame
	var count := items.item_count
	_click("ApplyItem")
	if not "已穿戴" in _find("BagNotice").text or items.item_count > count:
		_fail("equip from bag")
		return
	_click("CloseBag")
	_click("OpenEquip")
	var equipped := false
	for slot in ["Head","Body","Weapon","Wrist","Shoes","Accessory"]:
		if _find("Slot_" + slot).get_meta("item_id") == first:
			equipped = true
	if not equipped or weapon <= 0:
		_fail("gear did not sync")
		return
	_click("CloseButton")
	# 第二战未升级，保留本次受伤；先防御以免攻击过高直接结束战斗。
	_click("Challenge")
	await process_frame
	await process_frame
	while not _command("防禦"):
		await process_frame
	while not _command("行囊"):
		await process_frame
	await _capture("battle-bag")
	if not _command("金创药 ×5"):
		_fail("missing battle medicine")
		return
	_key(KEY_ESCAPE)
	if not _command("返回") or not _command("行囊") or not _command("金创药 ×5"):
		_fail("cancel spent medicine or turn")
		return
	if not _command("服用"):
		_fail("battle medicine confirmation")
		return
	while not _find("Identity"):
		_command("自動戰鬥")
		await process_frame
	_click("OpenBag")
	await process_frame
	if _find("ApplyItem").disabled or not "×4" in _find("BagTitle").text:
		_fail("map heal unavailable")
		return
	await _capture("bag")
	_click("ApplyItem")
	if not "×3" in _find("BagTitle").text or not "生命 +" in _find("BagNotice").text:
		_fail("map heal did not consume once")
		return
	_click("CloseBag")
	_click("BackToTitle")
	await process_frame
	await process_frame
	if not _find("ContinueJourney"):
		_fail("exit after medicine")
		return
	print("Inventory smoke: PASS journey ", hero_name)
	quit()
