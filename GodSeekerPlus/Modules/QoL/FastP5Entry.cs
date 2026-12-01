namespace GodSeekerPlus.Modules.QoL;

public sealed class FastP5Entry : Module {
	private static readonly GameObjectRef uiRef = new("GG_Atrium_Roof", "GG_Final_Challenge_Door", "Unlocked Set", "Inspect");

	public override bool DefaultEnabled => true;

	public override ToggleableLevel ToggleableLevel => ToggleableLevel.ChangeScene;

	private protected override void Load() =>
		On.PlayMakerFSM.Start += ModifyChallengeFSM;

	private protected override void Unload() =>
		On.PlayMakerFSM.Start -= ModifyChallengeFSM;

	private static void ModifyChallengeFSM(On.PlayMakerFSM.orig_Start orig, PlayMakerFSM self) {
		orig(self);

		if (uiRef.MatchGameObject(self.gameObject) && self.FsmName == "Challenge UI") {
			self.ChangeTransition("Wait", FsmEvent.Finished.Name, "Take Control");
			self.GetAction<SetFsmFloat>("Impact", 5).setValue = 0.75f;
			self.GetAction<Wait>("Dream Box Down", 3).time = 0.75f;

			LogDebug("P5 Challenge UI FSM modified");
		}
	}
}
