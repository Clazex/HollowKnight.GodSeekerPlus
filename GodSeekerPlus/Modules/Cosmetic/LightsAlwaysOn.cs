namespace GodSeekerPlus.Modules.Cosmetic;

public sealed class LightsAlwaysOn : Module {
	public override ToggleableLevel ToggleableLevel => ToggleableLevel.ChangeScene;

	private protected override void Load() =>
		On.GlowResponse.Start += AlwaysOn;

	private protected override void Unload() =>
		On.GlowResponse.Start -= AlwaysOn;

	private static void AlwaysOn(On.GlowResponse.orig_Start orig, GlowResponse self) {
		orig(self);

		if (self.gameObject.scene.name != "GG_Workshop") {
			return;
		}

		BossStatue statue = self.GetComponentInParent<BossStatue>();
		if (statue == null) {
			return;
		}

		// Disable original collision detection
		self.enabled = false;
		self.GetComponent<Collider2D>().enabled = false;

		self.Reflect().FadeTo(1f);

		LogDebug($"Turning light always on for {statue.name}");
	}
}
