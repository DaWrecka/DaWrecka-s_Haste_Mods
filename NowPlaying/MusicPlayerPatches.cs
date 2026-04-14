using HarmonyLib;
using Landfall.Haste;
using Landfall.Haste.Music;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace NowPlaying
{
	[HarmonyPatch(typeof(MusicPlayer))]
	internal class MusicPlayerPatches
	{
		private const string HASTE_ARTIST = "Karl Flodin & Erik Lyding";
		private static Dictionary<string, string> LandfallTrackNames = new Dictionary<string, string>()
		{
			{ "Agency Goons Theme (MASTER V1) 48-24", "Agency Goons Theme" },
			{ "Avas Theme (MASTER V1) 48-24", "Ava's Theme" },
			{ "BEATLEIPZIG V2", "Catching Weebohs" },
			{ "BIG RING V1", "Spatial Instability" },
			{ "BUBMLEBEAT V1", "Bumblebeat" },
			{ "CHOPADOODLE V1", "Niadas Flight" },
			{ "CHOPON V1", "Chasing the Captain" },
			{ "Captains Theme (MASTER V1) 48-24", "Captain's Theme" },
			{ "DIRTY AGENCY BEAT V1", "Orbital Threat" },
			{ "ENDBOSS V2", "Convergence (Final Showdown)" },
			{ "ETHERAL_A V1", "Heart of Darkness" },
			{ "ETHERAL_B V1", "Brave New Void" },
			{ "ETHERAL_C V1", "Into the Abyss" },
			{ "FINAL_A V1", "The Beginning of the End Pt. 1" },
			{ "FINAL_B V2", "The Beginning of the End Pt. 2" },
			{ "FINAL_C V2", "The Beginning of the End Pt. 3" },
			{ "FROG_A V2", "The Earthshaker (Run for it!)" },
			{ "FROG_B V2", "The Earthshaker (Manic Destruction)" },
			{ "FROG_C V1", "The Earthshaker (Manic Destruction)" },
			{ "HOUSEMONKEY V1", "Hunting for Clues" },
			{ "HUB_A V1", "An Unexpected Arrival" },
			{ "HUB_B V1", "Navigating the Timelines" },
			{ "HUB_C V1", "Rising Tensions" },
			{ "Heir Theme (MASTER V1) 48-24", "Niada's Theme" },
			{ "Keepers Theme (MASTER V1) 48-24", "Riza's Theme" },
			{ "LAVA V1", "Escape from Planet Lava" },
			{ "LIQUID JAM V1", "Learn to Fly" },
			{ "MAINMENU V2", "Broken Worlds" },
			{ "RESTORE_THE_WORLD V2", "Restore the World" },
			{ "Researcher Theme (MASTER V1) 48-24", "Gan's Theme" },
			{ "Run For Tomorrow (MASTER V2) 48-24", "Run For Tomorrow (feat. savannahXYZ)" },
			{ "SHARD1_FOR_A V2", "Through The Glades Pt. 1" },
			{ "SHARD1_FOR_B V1", "Through The Glades Pt. 2" },
			{ "SHARD1_FOR_C V1", "Through The Glades Pt. 3" },
			{ "SHARD2_DES_A V1", "Chopping Block Pt. 1" },
			{ "SHARD2_DES_B V1", "Chopping Block Pt. 2" },
			{ "SHARD2_DES_C V1", "Chopping Block Pt. 3" },
			{ "SHARD3_FOR_A V2", "Above The Trees Pt. 1" },
			{ "SHARD3_FOR_B V2", "Above The Trees Pt. 2" },
			{ "SHARD3_FOR_C V1", "Above the Trees Pt. 3" },
			{ "SHARD4_ICE_A V1", "Hands of Ice Pt. 1" },
			{ "SHARD4_ICE_B V1", "Hands of Ice Pt. 2" },
			{ "SHARD4_ICE_C V1", "Hands of Ice Pt. 3" },
			{ "SHARD5_DES_A V2", "Quicksand Pt. 1" },
			{ "SHARD5_DES_B V1", "Quicksand Pt. 2" },
			{ "SHARD5_DES_C V1", "Quicksand Pt. 3" },
			{ "SHARD6_ICE_A V1", "Glacial Expanse Pt. 1 " },
			{ "SHARD6_ICE_B V1", "Glacial Expanse Pt. 2" },
			{ "SHARD6_ICE_C V1", "Glacial Expanse Pt. 3" },
			{ "SHARD7_FOR_A V1", "Beneath the Roots Pt. 1" },
			{ "SHARD7_FOR_B V2", "Beneath the Roots Pt. 2" },
			{ "SHARD7_FOR_C V2", "Beneath the Roots Pt. 3" },
			{ "SHARD8_DES_A V2", "Sleeping Giants Pt. 1" },
			{ "SHARD8_DES_B_V1", "Sleeping Giants Pt. 2" },
			{ "SHARD8_DES_C V1", "Sleeping Giants Pt. 3" },
			{ "SHARD9_ICE_A V1", "Close to the Edge Pt. 1" },
			{ "SHARD9_ICE_B V1", "Close to the Edge Pt. 2" },
			{ "SHARD9_ICE_C V1", "Close to the Edge Pt. 3" },
			{ "SHOP V1", "Temporal Research Station" },
			{ "SNAKE_A V1", "Flying Serpent (Defying Physics)" },
			{ "SNAKE_B V2", "Flying Serpent (Stormwind)" },
			{ "SNAKE_C V2", "Flying Serpent (Ouroboros)" },
			{ "SONIC N BASS V1", "Heist!" },
			{ "Sage Theme (MASTER V1) 48-24", "Daro's Theme" },
			{ "TRUCK_A V1", "Agency Caravan (Distant Rumbles)" },
			{ "TRUCK_B V2", "Agency Caravan (Ambush)" },
			{ "TRUCK_C V2", "Agency Caravan (Battle of the Desert)" },
			{ "TUTORIAL V1", "Lessons in Gravity" },
			{ "Weeboh Theme (MASTER V1) 48-24", "Weeboh Theme" },
			{ "Wraiths Theme (MASTER V1) 48-24", "Wraith's Theme" },
			{ "Sage Theme salsa db", "Sage Theme salsa db" }
		};

		private static UI_NowPlaying UIComponent;

		[HarmonyPostfix]
		[HarmonyPatch("PlayNextSong")]
		public static void PostPlayNextSong(ref MusicPlayer __instance, MusicPlaylist newPlaylist, AudioClip clip, float fadeTime)
		{
			string title = clip.name;
			string artist = "(unknown)";

			if (LandfallTrackNames.TryGetValue(title, out string value))
			{
				title = value;
				artist = HASTE_ARTIST;
			}
			if (UIComponent == null)
				UIComponent = UI_NowPlaying.instance;

			if (UIComponent != null)
			{
				UIComponent.NotifyNewTrack(title, artist);
			}
			Debug.Log($"NowPlaying {title} - {artist}");
		}

		public static void RegisterUIComponent(UI_NowPlaying component)
		{
			UIComponent = component;
		}
	}
}
