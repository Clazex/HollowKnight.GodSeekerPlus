using UnityEngine.UI;

namespace GodSeekerPlus.Modules.BossChallenge;

public sealed class SegmentedP5 : Module {
	private const string dummySeqPD = "bossDoorStateTier5Segmented";

	private static readonly (int start, int end)[] segments = [
		(0, 10),
		(11, 16),
		(17, 22),
		(23, 28),
		(29, 35),
		(36, 41),
		(42, 48),
		(49, 52)
	];

	[LocalSetting]
	public static int selectedP5StartSegment = 0;

	[LocalSetting]
	public static int selectedP5EndSegment = selectedP5StartSegment;

	public override bool DefaultEnabled => true;

	public override ToggleableLevel ToggleableLevel => ToggleableLevel.ChangeScene;

	private static readonly SceneEdit radianceHandle = new(
		new("GG_Radiance", "Boss Control", "Absolute Radiance"),
		go => go.LocateMyFSM("Control")
			.GetAction<SetStaticVariable>("Ending Scene", 1)
			.setValue.boolValue = !IsRunning
	);

	private static BossSequence? sequence = null;

	private static bool doorOnline = false;
	private static GameObject? segP5 = null;

	private static GameObject? btnSelectionMode;
	private static GameObject? btnSegmentSingle;
	private static GameObject? btnSegmentStart;
	private static GameObject? btnSegmentEnd;

	private static bool linkedSelection = true;

	internal static bool IsRunning { get; private set; } = false;

	private static string SegmentStartName =>
		$"SegmentedP5/Segment/{selectedP5StartSegment}/Start".Localize();

	private static string SegmentEndName =>
		$"SegmentedP5/Segment/{selectedP5EndSegment}/End".Localize();

	private static string SegmentSingleName => $"{SegmentStartName} - {SegmentEndName}";


	private protected override void Load() {
		On.GameManager.BeginScene += SetupScene;
		On.BossSequenceController.SetupNewSequence += StartSequence;
		On.BossSequence.CanLoad += SkipNotSelectedScenes;
		On.BossDoorChallengeUI.Setup += SetupUI;
		radianceHandle.Enable();
		ModHooks.GetPlayerVariableHook += GetVarHook;
	}

	private protected override void Unload() {
		if (doorOnline) {
			doorOnline = false;
			UObject.Destroy(segP5);
		} else if (IsRunning) {
			_ = Ref.HC.StartCoroutine(Quit());
		}

		if (sequence != null) {
			sequence.achievementKey = "ENDINGD";
		}

		On.GameManager.BeginScene -= SetupScene;
		On.BossSequenceController.SetupNewSequence -= StartSequence;
		On.BossSequence.CanLoad -= SkipNotSelectedScenes;
		On.BossDoorChallengeUI.Setup -= SetupUI;
		radianceHandle.Disable();
		ModHooks.GetPlayerVariableHook -= GetVarHook;
	}

	private static void SetupScene(On.GameManager.orig_BeginScene orig, GameManager self) {
		orig(self);

		if (IsRunning && !BossSceneController.IsBossScene) {
			IsRunning = false;
			LogDebug("Segmented P5 sequence finished");
		}

		if (self.sceneName != "GG_Atrium_Roof") {
			doorOnline = false;
			return;
		}

		doorOnline = true;

		SetupDoor();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void SetupDoor() {
		#region Setup door

		var origP5 = GameObject.Find("GG_Final_Challenge_Door");
		segP5 = UObject.Instantiate(origP5);
		segP5.SetActive(false);
		segP5.name = "GG_Final_Challenge_Door_Segmented";
		segP5.transform.SetPosition2D(54.9279f, 21.85f);

		BossSequenceDoor door = segP5.GetComponent<BossSequenceDoor>();
		door.playerDataString = dummySeqPD;
		door.dreamReturnGate.name = "door_dreamReturnGG_" + segP5.name;
		door.dreamReturnGate.LocateMyFSM("Boss Sequence Finish")
			.RemoveTransition("Reset", FsmEvent.Finished.Name);

		if (sequence == null) {
			sequence = door.bossSequence;
		}

		#endregion

		#region Setup child objects

		GameObject orb = segP5.Child("gg_final_door_pieces", "gate orb")!;
		orb.SetParent(segP5);
		orb.GetTransformDelegate().Y += 2.5f;

		GameObject smoke = segP5.Child("gg_final_door_pieces", "shadow gate effects", "abyss particles", "wispy smoke")!;
		smoke.SetParent(segP5);
		smoke.GetTransformDelegate().Y += 2.5f;

		CameraLockArea camLock = segP5.Child("CameraLockArea")!.GetComponent<CameraLockArea>();
		camLock.cameraXMax += -42.5031f;
		camLock.cameraXMin += -42.5031f;
		camLock.cameraYMax += -54.1f;
		camLock.cameraYMin += -54.1f;

		PlayMakerFSM uiFsm = door.challengeFSM;
		uiFsm.ChangeTransition("Wait", FsmEvent.Finished.Name, "Take Control");
		uiFsm.GetAction<SetFsmFloat>("Impact", 5).setValue = 0.75f;
		uiFsm.GetAction<Wait>("Dream Box Down", 3).time = 0.75f;

		#endregion

		#region Destroy unused

		UObject.Destroy(segP5.Child("gg_top_door_open"));
		UObject.Destroy(segP5.Child("gg_final_door_pieces"));
		UObject.Destroy(segP5.Child("Lock Break Rumble Sound"));
		UObject.Destroy(segP5.Child("Lock Break Antic"));
		UObject.Destroy(segP5.Child("Lock Break"));
		UObject.Destroy(segP5.Child("Lock Set"));

		#endregion

		segP5.SetActive(true);

		LogDebug("Segmented P5 door setup finished");
	}


	private static void SetupUI(On.BossDoorChallengeUI.orig_Setup orig, BossDoorChallengeUI self, BossSequenceDoor door) {
		orig(self, door);

		if (door.gameObject != segP5) {
			// The UI is shared among all doors.
			// Only keep our modifications while the segmented door is shown.
			if (btnSelectionMode != null) {
				// The selection buttons remember the navigation links they replaced.
				if ((btnSegmentSingle ?? btnSegmentStart) is GameObject selectionButton
					&& self.gameObject.Child("Panel", "BeginButton") is GameObject beginBtnObj
					&& selectionButton.GetComponent<MenuButton>().navigation.selectOnDown is MenuButton prevNailButton
				) {
					MenuButton beginButton = beginBtnObj.GetComponent<MenuButton>();
					beginButton.navigation = beginButton.navigation with {
						selectOnDown = prevNailButton
					};
					prevNailButton.navigation = prevNailButton.navigation with {
						selectOnUp = beginButton
					};
				}

				UObject.Destroy(btnSelectionMode);
				btnSelectionMode = null;
				DestroySelectionButtons();
			}

			return;
		}

		selectedP5StartSegment = Mathf.Clamp(selectedP5StartSegment, 0, segments.Length - 1);
		selectedP5EndSegment = Mathf.Clamp(selectedP5EndSegment, selectedP5StartSegment, segments.Length - 1);

		// If the stored values are equal, defaults to linked, else defaults to separated.
		linkedSelection = selectedP5StartSegment == selectedP5EndSegment;

		// The description is hidden, its place will be taken by the selection mode button.
		self.descriptionText.text = string.Empty;
		self.titleTextSuper.text = "SegmentedP5/TitleText".Localize();

		if (btnSelectionMode != null) {
			// Created last time
			return;
		}

		if (self.gameObject.Child("Panel", "BeginButton") is not GameObject beginBtn) {
			return;
		}

		Transform parent = beginBtn.transform.parent;

		MenuButton beginMenuBtn = beginBtn.GetComponent<MenuButton>();
		MenuButton? nailMenuBtn = beginMenuBtn.navigation.selectOnDown as MenuButton;
		if (nailMenuBtn == null) {
			return;
		}

		// The selection mode button sits above the begin button,
		// created just like the original segment selector.
		btnSelectionMode = CloneButton(
			beginBtn, parent, "SelectionMode",
			new Vector3(0, 2.795f, 0)
		);

		MenuButton toggleMenuBtn = PrepareMenuButton(btnSelectionMode, (_) => {
			linkedSelection = !linkedSelection;
			RefreshSelectionUI(beginBtn, parent, beginMenuBtn, nailMenuBtn);
		});

		RefreshSelectionUI(beginBtn, parent, beginMenuBtn, nailMenuBtn);

		LogDebug("Segmented P5 UI setup finished");
	}

	private static GameObject CloneButton(
		GameObject template,
		Transform parent,
		string name,
		Vector3 position,
		float width = 440f,
		float offsetLocalX = 0f
	) {
		GameObject button = UObject.Instantiate(
			template, position, Quaternion.identity, parent
		);
		button.name = name;

		RectTransform rect = button.GetComponent<RectTransform>();
		rect.sizeDelta = new(width, 60);
		rect.localPosition += new Vector3(offsetLocalX, 0, 0);

		return button;
	}

	private static MenuButton PrepareMenuButton(GameObject button, Action<MenuButton> action) {
		EventTrigger eventTrigger = button.GetComponent<EventTrigger>();
		eventTrigger.triggers = [
			eventTrigger.triggers[1]
		];

		MenuButton menuButton = button.GetComponent<MenuButton>();
		menuButton.buttonType = MenuButton.MenuButtonType.CustomSubmit;
		menuButton.proceed = false;
		menuButton.submitAction = _ => action(menuButton);

		GameObject? textObj = button.Child("Text");
		if (textObj != null) {
			UObject.Destroy(textObj.GetComponent<AutoLocalizeTextUI>());
		}

		return menuButton;
	}

	private static void ApplyButtonText(GameObject button, string name, int fontSize = 28) {
		GameObject? textGo = button.Child("Text");
		if (textGo == null || !textGo.TryGetComponent<Text>(out Text? text)) {
			return;
		}

		if (text.GetComponent<AutoLocalizeTextUI>() is AutoLocalizeTextUI localizer) {
			UObject.Destroy(localizer);
		}

		text.fontSize = fontSize;
		text.font = Modding.Menu.MenuResources.Perpetua;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.text = name;
	}

	private static void DestroySelectionButtons() {
		UObject.Destroy(btnSegmentSingle);
		UObject.Destroy(btnSegmentStart);
		UObject.Destroy(btnSegmentEnd);

		btnSegmentSingle = null;
		btnSegmentStart = null;
		btnSegmentEnd = null;
	}

	private static void RefreshSelectionUI(
		GameObject template,
		Transform parent,
		MenuButton beginMenuBtn,
		MenuButton nailMenuBtn
	) {
		DestroySelectionButtons();

		MenuButton toggleMenuBtn = btnSelectionMode!.GetComponent<MenuButton>();
		MenuButton firstMenuBtn;

		if (linkedSelection) {
			// Linked selection uses one button to select both start and end.
			selectedP5EndSegment = selectedP5StartSegment;

			btnSegmentSingle = CloneButton(
				template, parent, "SelectSegment", new(0, 2.075f, 0)
			);
			ApplyButtonText(btnSegmentSingle, SegmentSingleName);

			firstMenuBtn = PrepareMenuButton(btnSegmentSingle, (firstMenuBtn) => {
				selectedP5StartSegment = (selectedP5StartSegment + 1) % segments.Length;
				selectedP5EndSegment = selectedP5StartSegment;

				ApplyButtonText(firstMenuBtn.gameObject, SegmentSingleName);
			});

			firstMenuBtn.navigation = firstMenuBtn.navigation with {
				mode = Navigation.Mode.Explicit,
				selectOnUp = toggleMenuBtn,
				selectOnDown = nailMenuBtn
			};
		} else {
			// Independent selection splits into two buttons.

			btnSegmentStart = CloneButton(
				template, parent, "SelectSegmentStart", new(0, 2.075f, 0),
				215, -112.5f
			);
			ApplyButtonText(btnSegmentStart, SegmentStartName, 24);
			MenuButton startMenuBtn = PrepareMenuButton(btnSegmentStart, (startMenuBtn) => {
				selectedP5StartSegment = selectedP5StartSegment < selectedP5EndSegment
					? selectedP5StartSegment + 1
					: 0;

				ApplyButtonText(startMenuBtn.gameObject, SegmentStartName, 24);
			});

			btnSegmentEnd = CloneButton(
				template, parent, "SelectSegmentEnd", new(0, 2.075f, 0),
				215, 112.5f
			);
			ApplyButtonText(btnSegmentEnd, SegmentEndName, 24);
			MenuButton endMenuBtn = PrepareMenuButton(btnSegmentEnd, (endMenuBtn) => {
				selectedP5EndSegment = selectedP5EndSegment < segments.Length - 1
					? selectedP5EndSegment + 1
					: selectedP5StartSegment;

				ApplyButtonText(endMenuBtn.gameObject, SegmentEndName, 24);
			});

			Navigation segmentNavigation = startMenuBtn.navigation with {
				mode = Navigation.Mode.Explicit,
				selectOnUp = toggleMenuBtn,
				selectOnDown = nailMenuBtn,
				selectOnLeft = startMenuBtn,
				selectOnRight = endMenuBtn
			};
			startMenuBtn.navigation = segmentNavigation;
			endMenuBtn.navigation = segmentNavigation;

			firstMenuBtn = startMenuBtn;
		}

		toggleMenuBtn.navigation = toggleMenuBtn.navigation with {
			mode = Navigation.Mode.Explicit,
			selectOnUp = beginMenuBtn,
			selectOnDown = firstMenuBtn
		};
		beginMenuBtn.navigation = beginMenuBtn.navigation with {
			selectOnDown = toggleMenuBtn
		};
		nailMenuBtn.navigation = nailMenuBtn.navigation with {
			selectOnUp = firstMenuBtn
		};

		ApplyButtonText(
			btnSelectionMode!,
			$"SegmentedP5/Selection/{(linkedSelection ? "Linked" : "Separated")}".Localize()
		);
	}


	private static void StartSequence(
		On.BossSequenceController.orig_SetupNewSequence orig,
		BossSequence sequence,
		BossSequenceController.ChallengeBindings bindings,
		string playerData
	) {
		orig(sequence, bindings, playerData);

		if (playerData == dummySeqPD) {
			IsRunning = true;
			sequence.achievementKey = "";
		} else {
			if (sequence.name == "Boss Sequence Tier 5") {
				sequence.achievementKey = "ENDINGD";
			}

			return;
		}

		// The skip logic affects only BSC,
		// FSM transition happens by a fixed room name.
		// We want to change that accordingly.
		// Tricks BSC into finding the first room by setting index to -1.
		BossSequenceControllerR.bossIndex = -1;
		BossSequenceControllerR.IncrementBossIndex();
		int firstSceneIndex = BossSequenceController.BossIndex;
		segP5!.GetComponent<BossSequenceDoor>()
			.challengeFSM.GetVariable<FsmString>("To Scene")
			.Value = sequence.GetSceneAt(firstSceneIndex);

		if (firstSceneIndex != 0) {
			ConfigureBSCAfterSetup(() => {
				// This gets invoked in BSC for room #0.
				// Hence invoke here manually if we don't start there.
				BossSequenceController.ApplyBindings();

				// The following functionalities from 3 other modules are
				// to simulate a mid-run status.
				// We don't bother to do that in room #0 as well, since that
				// can't happen in a real run.

				if (ModuleManager.IsModuleLoaded<AddSoul>()) {
					AddSoul.Add();
				}

				if (ModuleManager.IsModuleLoaded<ActivateFury>()) {
					// Fury in GG_Spa doesn't make sense, do actual work in
					// next room instead.
					ConfigureBSCAfterSetup(ActivateFury.Activate);
				}

				if (ModuleManager.IsModuleLoaded<AddLifeblood>()) {
					AddLifeblood.Add();
				}
			});
		}

		LogDebug("Starting segmented P5 sequence");
	}

	/// <summary>
	/// Add a callback to be run after next <see cref="BossSceneController.SetupEvent"/>,
	/// i. e. entry of next boss room.
	///
	/// The caller should ensure there is indeed a "next boss room" for the
	/// callback to be called at a reasonable time.
	///
	/// The original setup event together with the callback becomes the new
	/// setup event.
	/// </summary>
	/// <param name="action">callback</param>
	private static void ConfigureBSCAfterSetup(Action action) {
		BossSceneController.SetupEventDelegate oldSetupEvent = BossSceneController.SetupEvent;
		BossSceneController.SetupEvent = (self) => {
			oldSetupEvent(self);
			action.Invoke();
		};
	}

	private static bool SkipNotSelectedScenes(On.BossSequence.orig_CanLoad orig, BossSequence self, int index) {
		int start = segments[selectedP5StartSegment].start;
		int end = segments[selectedP5EndSegment].end;
		return (!IsRunning || (index >= start && index <= end)) && orig(self, index);
	}

	private static object GetVarHook(Type type, string name, object value) => name == dummySeqPD
		? BossSequenceDoor.Completion.None with {
			canUnlock = true,
			unlocked = true
		}
		: value;

	private static IEnumerator Quit() {
		IsRunning = false;

		yield return new WaitWhile(() => Ref.GM.gameState == GameState.PAUSED);

		_ = Ref.HC.StartCoroutine(HeroControllerR.Die());

		LogDebug("Force quiting Segmented P5 sequence");
	}


}
