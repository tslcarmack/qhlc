extends SceneTree

# Run with Godot .NET --headless --fixed-fps 30 --script res://tests/godot/battle_smoke.gd
func _initialize() -> void:
	_run.call_deferred()
	create_timer(240).timeout.connect(func(): _fail("Timed out"))

func _fail(reason: String) -> void:
	push_error("Battle smoke: " + reason)
	quit(1)

func _press(commands: Node, prefix: String) -> bool:
	for button in commands.get_children():
		if button is Button and not button.disabled and button.text.begins_with(prefix):
			print("Battle smoke: ", button.text)
			button.pressed.emit()
			return true
	return false

# With a rendering driver and --fixed-fps 30, pass -- --capture and a scenario flag.
func _capture(name: String, count: int) -> void:
	for frame in count:
		await RenderingServer.frame_post_draw
		var image = root.get_texture().get_image()
		if image.save_png("res://.godot/%s-%03d.png" % [name, frame]) != OK:
			_fail("Could not capture " + name)
			return
	print("Battle capture: ", name, " ", count, " frames")
	quit()

# 视图节点原点是脚底；贴图底边应落在原点附近，允许动作抖动和 002 族 +29 后的余量。
func _sprite_planted(sprite: Sprite2D, label: String) -> bool:
	if sprite == null or sprite.texture == null:
		_fail("Missing sprite for plant check: " + label)
		return false
	var foot_gap := sprite.position.y + sprite.texture.get_height()
	if foot_gap < -8.0 or foot_gap > 16.0:
		_fail("%s not planted on origin: foot gap %s" % [label, foot_gap])
		return false
	return true

func _run() -> void:
	var main = load("res://scenes/core/Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	var enter = main.find_child("EnterButton", true, false)
	if not enter:
		_fail("Missing login button")
		return
	enter.pressed.emit()
	await process_frame
	await process_frame
	if not main.has_node("WorldMap/Sorted/Player"):
		_fail("Map not mounted")
		return
	var player_sprite = main.get_node("WorldMap/Sorted/Player/Sprite")
	if not _sprite_planted(player_sprite, "Map player"):
		return
	var sorted = main.get_node("WorldMap/Sorted")
	for child in sorted.get_children():
		if str(child.name).begins_with("Enemy_"):
			var enemy_sprites = child.find_children("*", "Sprite2D", true, false)
			if enemy_sprites.is_empty() or not _sprite_planted(enemy_sprites[0], "Map " + str(child.name)):
				return
	main.EnterBattle()
	await process_frame
	await process_frame
	var battle = main.get_node_or_null("StateUiLayer/Battle")
	if not battle or not battle.get_node("Ground").texture:
		_fail("Missing battlefield or background")
		return
	var args = OS.get_cmdline_user_args()
	var ground = battle.get_node("Ground").texture
	var expected_field = "FField101.bmp"
	for arg in args:
		if arg.begins_with("--battle-field=") and arg != "--battle-field=0":
			expected_field = "FField%s.bmp" % arg.get_slice("=", 1)
	if ground.resource_name != expected_field or ground.get_size() != Vector2(800, 600) or ground == battle.get_node("Backdrop").texture:
		_fail("Unexpected battlefield: " + ground.resource_name)
		return
	var full = "--full-battle" in args
	var field = battle.get_node("Battlefield")
	var music = battle.get_node_or_null("BattleMusic")
	if not music or not music.playing or not music.stream is AudioStreamWAV or music.stream.loop_mode != AudioStreamWAV.LOOP_FORWARD or music.stream.loop_end <= 0:
		_fail("Missing looping battle music")
		return
	var floor_rect = battle.get_node("Ground")
	var expected_offset = ((battle.size - ground.get_size()) / 2.0).floor()
	if field.global_scale != Vector2.ONE or floor_rect.size != ground.get_size() or floor_rect.position != expected_offset or field.position != expected_offset + Vector2(400, 335):
		_fail("Battlefield and ground must share the native pixel grid")
		return
	var actors = field.find_children("Actor_*", "Node2D", false, false)
	var slots = {}
	var floor_image = ground.get_image() if "--capture" in args else null
	for actor in actors:
		if actor.global_scale != Vector2.ONE:
			_fail("Scaled actor: " + actor.name)
			return
		if floor_image and not floor_image.get_pixelv(Vector2i(actor.global_position - floor_rect.global_position)).a:
			_fail("Actor outside battlefield: " + actor.name)
			return
		var sprites = actor.find_children("*", "Sprite2D", true, false)
		if sprites.is_empty() or not sprites[0].texture:
			_fail("Missing character sprite: " + actor.name)
			return
		if not _sprite_planted(sprites[0], str(actor.name)):
			return
		slots[actor.position] = true
	if slots.size() != (20 if full else 5) or actors.size() != slots.size():
		_fail("Unexpected formation: %s" % slots)
		return
	var commands = battle.get_node("Hud/CommandPanel/CommandLayout/Commands")
	if full:
		while not commands.get_child_count():
			await process_frame
		if not _press(commands, "攻擊") or not _press(commands, "1/2"):
			_fail("Missing target page")
			return
		if "--capture" in args:
			await _capture("full", 2)
			return
		var last = field.get_node("Actor_1010").find_children("*", "ProgressBar", true, false)[0]
		var hp = last.value
		if not _press(commands, "10 "):
			_fail("Missing last target")
			return
		await create_timer(0.7).timeout
		if last.value >= hp:
			_fail("Attack missed last target")
			return
		print("Battle smoke: PASS 10v10")
		quit()
		return
	var names = {"stone":"落石術", "arrows":"火箭", "ice":"冰封", "wall":"冰牆", "roots":"樹精", "contact":"會心一擊", "voodoo":"巫毒", "multiice":"三人冰封", "twin":"連擊", "light":"烈焰之光"}
	names.merge({"boundary":"結界", "doom":"天崩地裂", "thunder":"全體天雷", "sand":"飛砂走石", "throwstone":"投石"})
	names.merge({"phoenix":"鳳凰", "beacon":"烽火燎原", "midphoenix":"招喚中鳳", "bigphoenix":"招喚大鳳"})
	names["rollstone"] = "滾石"
	names["flyfire"] = "飛燄劍"
	names["firedragon"] = "狂龍噬日"
	names["firedance"] = "炎之舞"
	names["whirlwind"] = "旋風"
	names["fountain"] = "湧泉"
	names["mirror"] = "鏡"
	names["goldshield"] = "金鐘罩"
	names.merge({"trap":"陷阱", "horizontal":"橫掃千軍", "elephants":"驅象突", "war":"戰象衝鋒"})
	names.merge({"quake":"地動破", "meteor":"流星鐵砲", "wolf":"狼星砲", "snake":"黑屠岩王殺"})
	names.merge({"axe":"割天裂魂斧", "wave":"無間震波", "log":"擂木", "roll":"滾石"})
	names["sunblade"] = "殛陽劍"
	names.merge({"ragfire":"烈火", "fireball":"火球", "fwheel":"火輪"})
	names.merge({"grasstree":"地牙", "earthsword":"地裂無雙劍"})
	names["bombpunch"] = "火爆一擊"
	names.merge({"army":"萬馬奔騰", "through":"白虹貫日", "rocky":"岩怪", "watergod":"水神", "basalt":"玄武"})
	names.merge({"taishan":"泰山壓頂", "middragon":"招喚中龍", "midtiger":"召喚中白虎"})
	var scenario = "stone"
	for key in names:
		if "--" + key in args: scenario = key
	var skill = names[scenario]
	var summon = scenario.ends_with("phoenix") or scenario in ["middragon", "midtiger", "rocky", "watergod", "basalt"]
	var caster = field.get_node("Actor_1")
	var home = caster.position
	var victim = field.get_node("Actor_1001")
	var status = {"ice":"Frozen", "multiice":"Frozen", "wall":"IceWall", "roots":"Roots", "boundary":"Boundary"}.get(scenario)
	if scenario == "whirlwind": status = "Whirlwind"
	if scenario == "goldshield": status = "GoldShield"
	var recipient = caster if scenario in ["wall", "boundary", "goldshield"] else victim
	if not _press(commands, "特技"):
		_fail("Missing skills command")
		return
	if "--all-skills" in args:
		var family = {"voodoo":"暗系", "multiice":"其他", "twin":"風系", "light":"光系", "thunder":"其他", "ice":"水系"}.get(scenario,"地系")
		if scenario.ends_with("phoenix") or scenario in ["beacon", "through", "flyfire", "bombpunch", "firedragon", "ragfire", "fireball", "fwheel", "contact", "firedance"]: family = "火系"
		if scenario in ["watergod", "wall", "fountain"]: family = "水系"
		if scenario == "sunblade": family = "火系"
		if scenario == "basalt": family = "暗系"
		if scenario in ["middragon", "whirlwind"]: family = "風系"
		if scenario == "midtiger": family = "光系"
		if not _press(commands, family):
			_fail("Missing family: " + family)
			return
		for page in 20:
			if commands.get_children().any(func(b): return b.text.begins_with(skill + " ")): break
			if not _press(commands, ">"):
				_fail("Missing next page")
				return
	if not _press(commands, skill + " ") or not _press(commands, ""):
		_fail("Could not submit skill")
		return
	var fx = battle.get_node("Battlefield/BattleFxPlayer")
	var bars = []
	for uid in [1001, 1002]:
		bars.append(battle.get_node("Battlefield/Actor_%d" % uid).find_children("*", "ProgressBar", true, false)[0])
	var before = bars.map(func(bar): return bar.value)
	if "--capture" in args:
		await _capture(scenario, 180 if summon else (120 if scenario in ["doom", "thunder", "sand"] else 90))
		return
	var dash_lift = scenario in ["through", "firedragon"]
	var leap = scenario in ["grasstree", "earthsword", "fountain", "axe", "ragfire", "fwheel", "contact", "sunblade"] or dash_lift
	await create_timer(0.13 if leap else 0.36).timeout
	var distance = caster.position.distance_to(victim.position)
	var close = scenario == "twin"
	if scenario == "mirror" and caster.position != home:
		_fail("Mirror caster stepped out of formation")
		return
	if not leap and scenario != "mirror" and ((close and distance > 75) or (not close and abs(caster.position.x) > 60)):
		_fail("Unexpected cast position: %s" % caster.position)
		return
	if not fx.IsPlaying() or bars.map(func(bar): return bar.value) != before:
		_fail("Expected skill in flight before damage")
		return
	var hp_steps = []
	var reached_target = false
	var saw_shadow = false
	var crossed_back = false
	var exited_above = false
	var lifted = false
	var motion = victim.find_children("*", "Sprite2D", true, false)[0].get_parent()
	var max_motion = 0.0
	var star_frames = {}
	var trap_stage = 0
	for frame in 240:
		await process_frame
		max_motion = max(max_motion, motion.position.length())
		if scenario == "mirror" and caster.position != home:
			_fail("Mirror must be cast from home")
			return
		if scenario == "rocky" and motion.has_node("DizzyStars"):
			var stars = motion.get_node("DizzyStars")
			if stars.visible and stars.texture: star_frames[stars.frame] = true
		if scenario == "sunblade":
			if caster.position.y < -250: exited_above = true
			if exited_above and abs(caster.position.distance_to(victim.position) - 50) < 1 and bars[0].value < before[0]: reached_target = true
		if scenario == "wall":
			var shield = caster.get_node("Statuses/IceWall")
			if shield.visible and abs(shield.global_position.x - field.global_position.x - home.x + 15) > 0.1:
				_fail("Ice wall left the protected slot")
				return
		if scenario == "contact":
			if fx.has_node("ThroughShadow") and fx.get_node("ThroughShadow").visible: saw_shadow = true
			if abs(caster.position.distance_to(victim.position) - 50) < 1 and bars[0].value < before[0]: reached_target = true
		if scenario == "ragfire" and (caster.position - victim.position).distance_to(Vector2(53, 28)) < 1:
			reached_target = true
		if scenario == "fwheel" and abs(caster.position.x - victim.position.x) < 30:
			reached_target = true
		if dash_lift:
			if caster.position.distance_to(victim.position) < 5: reached_target = true
			if fx.has_node("ThroughShadow") and fx.get_node("ThroughShadow").visible: saw_shadow = true
		if scenario == "fountain" and is_equal_approx(motion.position.y, -118.0): lifted = true
		if scenario == "trap":
			if trap_stage == 0 and motion.position.x < -8 and motion.position.y < -24: trap_stage = 1
			if trap_stage == 1 and motion.position.x > 14 and motion.position.y < -8 and bars[0].value == before[0]: trap_stage = 2
			if trap_stage == 2 and motion.position == Vector2.ZERO and bars[0].value < before[0]: trap_stage = 3
		if scenario == "axe" and (caster.position - victim.position).distance_to(Vector2(200, 110)) < 1 and bars[0].value < before[0]:
			reached_target = true
		if scenario in ["grasstree", "earthsword", "fountain"]:
			var contact = caster.position - victim.position
			if contact.distance_to(Vector2(53, 28)) < 1 and bars[0].value < before[0]: reached_target = true
		if scenario == "bombpunch":
			var delta_to_victim = caster.position - victim.position
			if delta_to_victim.distance_to(Vector2(53, 28)) < 1 and bars[0].value < before[0]: reached_target = true
			if reached_target and caster.position.y < -290: exited_above = true
		if scenario == "flyfire":
			var offset = caster.position - victim.position
			if offset.distance_to(Vector2(-53, -28)) < 1 and bars[0].value < before[0]: reached_target = true
			if reached_target and offset.distance_to(Vector2(53, 28)) < 1: crossed_back = true
		if summon and frame < (36 if scenario == "rocky" else 60) and bars[0].value != before[0]:
			_fail("Damage before summon attack")
			return
		if bars[0].value != before[0] and not hp_steps.has(bars[0].value): hp_steps.append(bars[0].value)
		if not fx.IsPlaying() and caster.position == home: break
	if scenario == "bombpunch" and (not exited_above or hp_steps.size() != 1):
		_fail("Bomb punch missed contact, vertical return or single damage resolution")
		return
	if scenario == "flyfire" and (not crossed_back or hp_steps.size() != 1):
		_fail("Fly-fire missed a side or resolved damage more than once")
		return
	if scenario == "fountain" and (not lifted or motion.position != Vector2.ZERO):
		_fail("Fountain failed to lift the victim or release it after landing")
		return
	if leap and (not reached_target or hp_steps.size() != 1):
		_fail("Leap missed contact or duplicated damage")
		return
	if (dash_lift or scenario == "contact") and (not saw_shadow or fx.get_node("ThroughShadow").visible):
		_fail("Through shadow lifetime mismatch")
		return
	if scenario == "rocky" and not star_frames.is_empty() and (star_frames.size() != 6 or not motion.get_node("DizzyStars").visible):
		_fail("Stun stars must keep looping after the summon leaves")
		return
	if scenario in ["earthsword", "quake", "elephants", "war", "doom", "snake", "horizontal", "meteor", "wolf", "axe", "wave"] and (max_motion < 22 or motion.position != Vector2.ZERO):
		_fail("Missing or lingering impact motion: %s %s" % [scenario, max_motion])
		return
	if scenario == "trap" and (trap_stage != 3 or motion.position != Vector2.ZERO):
		_fail("Trap victim failed motion stage %d or did not return home" % trap_stage)
		return
	if scenario in ["trap", "rocky", "horizontal", "throwstone", "firedance", "fireball"] and hp_steps.size() != 1:
		_fail("Expected a single HP change on the primary target")
		return
	if scenario == "sand" and hp_steps.size() != 1:
		_fail("Expected a single damage resolution for both volleys")
		return
	if scenario == "twin" and hp_steps.size() != 2:
		_fail("Expected two HP steps: %s" % [hp_steps])
		return
	if fx.IsPlaying() or caster.position != home:
		_fail("Actor did not return home")
		return
	if scenario == "mirror":
		if bars.map(func(bar): return bar.value) != before:
			_fail("Mirror buff damaged an enemy")
			return
	elif status:
		var sprite = recipient.get_node("Statuses/" + status)
		if not sprite.is_visible_in_tree() or not sprite.texture or bars.map(func(bar): return bar.value) != before:
			_fail("Missing persistent " + status)
			return
		if scenario == "goldshield":
			var layer = sprite.texture as AtlasTexture
			if not layer or layer.region.end.y != layer.atlas.get_height() or sprite.position.y + layer.get_height() * 0.5 != 45:
				_fail("Gold shield did not keep the landing frame and anchor")
				return
		if scenario == "multiice" and not field.get_node("Actor_1002/Statuses/Frozen").is_visible_in_tree():
			_fail("Second target missing freeze")
			return
		if scenario == "whirlwind":
			var body = victim.find_children("*", "Sprite2D", true, false)[0]
			var anchor = victim.position
			for cycle in 2:
				var frames = {}
				var facings = {}
				for tick in 30:
					await process_frame
					if not sprite.is_visible_in_tree() or victim.position != anchor or body.offset.y >= 0:
						_fail("Whirlwind stopped or moved the target slot")
						return
					frames[sprite.frame] = true
					facings[body.texture] = true
				if frames.size() != 6 or facings.size() < 8 or fx.IsPlaying():
					_fail("Whirlwind did not loop independently of the cast")
					return
	elif bars[0].value >= before[0] or (summon or scenario in ["army", "arrows", "voodoo", "light", "doom", "thunder", "beacon", "sand", "throwstone",
			"horizontal", "elephants", "war", "meteor", "wolf", "snake"]) != (bars[1].value < before[1]):
		_fail("Incorrect targets at impact")
		return
	print("Battle smoke: impact HP ", before, " -> ", bars.map(func(bar): return bar.value))
	if "--all-skills" in args:
		var text = battle.get_node("Hud/LogPanel/Log").get_parsed_text()
		if not text.contains(skill) or (scenario == "voodoo" and not text.contains("SP -")):
			_fail("Missing skill resolution: " + text)
			return
		print("Battle smoke: PASS ", scenario)
		quit()
		return
	for frame in 120:
		await process_frame
		if _press(commands, "自動戰鬥"):
			break
	var log_text = battle.get_node("Hud/LogPanel/Log").get_parsed_text()
	if not log_text.contains("使用"):
		_fail("No skill resolved: " + log_text)
		return
	while is_instance_valid(battle):
		await process_frame
	if is_instance_valid(music):
		_fail("Battle music survived return to map")
		return
	if not main.has_node("WorldMap/Sorted/Player/Sprite"):
		_fail("No map after battle")
		return
	print("Battle smoke: PASS")
	quit()
