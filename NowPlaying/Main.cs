using HarmonyLib;
using System.IO;
using System.Reflection;
using Unity.Mathematics;
using Landfall.Haste;
using Landfall.Modding;
using UnityEngine;
using UnityEngine.Localization;
using Zorro.Settings;

namespace NowPlaying
{
	[LandfallPlugin]
	public class NowPlayingPlugin
	{
		#region[Declarations]
		public const string
				MODNAME = "NowPlaying",
				AUTHOR = "dawrecka",
				GUID = "com." + AUTHOR + "." + MODNAME,
				version = "0.1.0.3";
		private const string pluginName = "Now Playing";
		#endregion

		internal static string ModPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		private static string Executing = "";

		static NowPlayingPlugin()
		{
			Debug.Log($"NowPlaying v{version} now loading");
			new Harmony(GUID).PatchAll();
			

			Debug.Log("NowPlaying patched");
		}
	}

	[HasteSetting]
	public class TimerSetting : FloatSetting, IExposedSetting
	{
		public override void ApplyValue() => UI_NowPlaying.SetFadeTime(Value);
		protected override float GetDefaultValue() => 5f;
		protected override float2 GetMinMaxValue() => new float2(0f, 15f);
		public LocalizedString GetDisplayName() => new UnlocalizedString("Now Playing display timeout (use 0 for infinite)");
		public string GetCategory() => SettingCategory.General;
	}
}
