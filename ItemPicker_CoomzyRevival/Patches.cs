using HarmonyLib;
using ItemPicker;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace ItemPicker_CoomzyRevival
{
	[HarmonyPatch(typeof(ItemDatabase))]
	public class ItemDatabasePatcher
	{
		[HarmonyPrefix]
		[HarmonyPatch("ItemIsAcceptable")]
		public static bool PreItemIsAcceptable(
			ItemDatabase __instance,
			ItemInstance itemInstance,
			TagInteraction tagInteraction,
			List<ItemTag> itemTags,
			GetRandomItemFlags randomItemFlags,
			ref List<ItemInstance> excludedItems)
		{
			if (ItemPickerUpdater.IsRunning() && ItemPickerUpdater.disabledItems.Count > 0)
			{
				if(excludedItems == null) { excludedItems = new List<ItemInstance>(); }
				excludedItems = excludedItems.Concat(ItemPickerUpdater.disabledItems.ToList()).ToList();
			}

			return true;
		}
		
	}

	[HarmonyPatch(typeof(UI_UnlockedItemsScreen))]
	public class UnlockedItemsScreenPatcher
	{
		[HarmonyPostfix]
		[HarmonyPatch(nameof(UI_UnlockedItemsScreen.SpawnIcons))]
		public static void PostSpawnIcons(UI_UnlockedItemsScreen __instance)
		{
			foreach (var icon in __instance.icons)
			{
				try
				{
					var itemIcon = icon.GetComponentInChildren<UI_ItemIcon>();
					var item = itemIcon.itemRef;
					if (ItemPickerUpdater.disabledItems.Contains(item))
					{
						itemIcon.icon.color = new Color(0.5f, 0.5f, 0.5f, 1f);
					}
				}
				catch { }
			}
		}

	}

}
