extends "res://tests/godot/campaign_smoke.gd"

# 只向视口发送可见坐标，不改角色位置或战役档案。
func _feet() -> Vector2:
	return (_find("Sorted").get_node("Player") as Node2D).global_position

func _walk(point: Vector2) -> void:
	var screen: Vector2 = _find("Sorted").get_global_transform_with_canvas() * point
	if not root.get_visible_rect().has_point(screen):
		_fail("waypoint outside viewport " + str([point, screen, _feet()]))
		return
	_tap(screen)
	for frame in 360:
		await process_frame
		if _feet().distance_to(point) < 3:
			await create_timer(0.32).timeout
			return
	_fail("walk stalled " + str([point, screen, _feet(), root.gui_get_hovered_control()]))

func _approach(id: String) -> void:
	if _find("RegionExit") or _find("OpenTown") or _find("TradeTab") or _find("InnTab") or _find("OfficeTab"):
		_fail("remote shortcut")
		return
	var target: Vector2 = _find(id).get_parent().global_position
	var far := _feet().distance_to(target) > 68
	_click(id)
	if far and _find("QuestVeil").visible:
		_fail("remote dialogue " + id)
		return
	for frame in 360:
		if _find("QuestVeil").visible:
			if _feet().distance_to(target) > 68:
				_fail("dialogue too far " + id)
			return
		await process_frame
	_fail("approach stalled " + str([id, target, _feet(), root.gui_get_hovered_control()]))

func _visit(id: String) -> void:
	if _find("AreaName").text in ["涿郡", "涿郡广场"] and abs(_feet().x - _find(id).get_parent().global_position.x) > 350:
		await _walk(Vector2(930, 550))
	await _approach(id)
	if _find("TownVeil").visible or not _find("QuestFirst").visible:
		_fail("service skipped greeting " + id)
		return
	await _capture("greeting-" + id)
	_click("QuestFirst")
	if not _find("TownVeil").visible or _find("QuestVeil").visible or _find("MarketStall").is_visible_in_tree() == (id == "TalkOffice"):
		_fail("wrong service " + id)

# 最长场景含三趟全程步行，仍使用实际移动速度和真实视口点击。
func _scenario_timeout() -> float:
	return 540

func _cross(id: int, area: String, entry: Vector2, waypoints: Array, ground := false) -> bool:
	for point in waypoints:
		await _walk(point)
	var before: String = _find("AreaName").text
	if ground:
		_tap(_find("Sorted").get_global_transform_with_canvas() * Vector2(1350, 110))
	else:
		_click("RoadSign" + str(id))
	if _find("AreaName").text != before:
		_fail("instant travel")
		return false
	for frame in 420:
		await process_frame
		if not _find("AreaName") or _find("AreaName").text == before:
			continue
		await create_timer(0.35).timeout
		var save: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("user://test/rpg-smoke.json"))
		if _feet() != entry or Vector2(save.X, save.Y) != entry or save.AreaId != id or _find("AreaName").text != area:
			_fail("arrival or return loop " + str([area, entry, _find("AreaName").text, _feet()]))
			return false
		await _capture("entry-" + str(id))
		return true
	_fail("travel to " + area + str([_feet(), root.gui_get_hovered_control()]))
	return false

func _travel(area: String) -> bool:
	if area == "卢龙口":
		if _find("AreaName").text == "涿郡":
			if not await _cross(10901, "北斗星君的家", Vector2(930,450), []):
				return false
			if not await _cross(10851, "涿郡", Vector2(730,430), []):
				return false
			if not await _cross(12003, "涿郡广场", Vector2(530,510), [Vector2(930,550), Vector2(1130,390), Vector2(1250,330)], true):
				return false
		if _find("RoadSign10851"):
			_fail("invented reverse gate")
			return false
		if _feet().x < 850:
			await _walk(Vector2(830,630))
		elif _feet().y < 600:
			await _walk(Vector2(930,650))
		if not await _cross(12002, "涿郡街市", Vector2(130,370), [Vector2(1030,750)]):
			return false
		if not await _cross(12001, "涿郡城", Vector2(110,910), [Vector2(530,490), Vector2(830,490), Vector2(1030,490)]):
			return false
		if not await _cross(12000, "幽州", Vector2(1230,590), [Vector2(210,1010), Vector2(410,1110), Vector2(590,1170), Vector2(550,1270), Vector2(450,1370), Vector2(250,1510)]):
			return false
		_click("BackToTitle")
		await process_frame
		await process_frame
		_click("ContinueJourney")
		await process_frame
		await process_frame
		if _find("AreaName").text != "幽州" or _feet() != Vector2(1230,590):
			_fail("transit resume")
			return false
		if not await _cross(12421, "卢龙关", Vector2(150,810), [Vector2(1510,390), Vector2(1810,230), Vector2(2010,230)]):
			return false
		return await _cross(10965, area, Vector2(150,3090), [Vector2(650,750)])
	if _feet().x > 390:
		await _walk(Vector2(330,2950))
	if not await _cross(12421, "卢龙关", Vector2(850,770), []):
		return false
	if not await _cross(12000, "幽州", Vector2(2190,190), [Vector2(510,750), Vector2(330,750)]):
		return false
	if not await _cross(12001, "涿郡城", Vector2(170,1630), [Vector2(1890,310), Vector2(1590,470)]):
		return false
	if not await _cross(12002, "涿郡街市", Vector2(1170,510), [Vector2(370,1430), Vector2(570,1250), Vector2(490,1110), Vector2(290,1030), Vector2(190,950)]):
		return false
	if not await _cross(12003, area, Vector2(1210,830), [Vector2(870,390), Vector2(570,370), Vector2(270,370)]):
		return false
	await _walk(Vector2(930,550))
	return true
