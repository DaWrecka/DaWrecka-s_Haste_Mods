using HarmonyLib;
using Landfall.Haste;
using Landfall.Modding;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using Zorro.ControllerSupport;
using Zorro.Core;
using Zorro.Settings;

#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace ItemPicker;

[LandfallPlugin]
public class Program
{
	static Program()
	{
		var go = new GameObject(nameof(ItemPickerUpdater));
		UnityEngine.Object.DontDestroyOnLoad(go);
		go.AddComponent<ItemPickerUpdater>();
		new Harmony("Coomzy.ItemPicker").PatchAll();
	}
}

public class ItemPickerUpdater : MonoBehaviour
{
	public static List<ItemInstance> items = new List<ItemInstance>();
	public static HashSet<ItemInstance> disabledItems = new HashSet<ItemInstance>();
	private static readonly string savePath = System.IO.Path.Combine(Application.persistentDataPath, "Mods/ItemPicker/SavedItems.txt");

	public static InputAction addSelectedItemAction = new InputAction("addSelectedItem", InputActionType.Button);
	public static InputAction resetItemsAction = new InputAction("resetItemsAction", InputActionType.Button);
	public static InputAction toggleItemAction = new InputAction("toggleItemAction", InputActionType.Button);
	private static bool bCurrentlyInRun = false; // Used to indicate if the player is currently mid-run. If the player is in the hub, we don't want to exclude items
	private static bool bUpdateIcons = false; // Set when the Reset action is used, to indicate that icons flagged as disabled need to be re-enabled

	public static bool IsRunning() // If the player is not currently in a run, we don't want to do any restriction of items. 
	{
		return bCurrentlyInRun;
	}

	public void Awake()
	{
		StartCoroutine(WaitForLoad());
	}

	IEnumerator WaitForLoad()
	{
		Debug.Log("ItemPickerUpdater.WaitForLoad() begin");
		yield return new WaitUntil(() => GameHandler.Instance != null && GameHandler.Instance.SettingsHandler != null);
		Debug.Log("ItemPickerUpdater.WaitForLoad() done waiting for SettingsHandler");

		var setting = GameHandler.Instance.SettingsHandler.GetSetting<ResetItemsTypeSetting>();

		if (setting == null)
			yield break;

		if (setting.Value != ResetItemsType.Never)
			yield break;

		yield return new WaitUntil(() => ItemDatabase.instance != null && ItemDatabase.instance.items.Count > 0);

		LoadItems();
	}

	// This does work
	public IEnumerator Start()
	{
		yield return new WaitUntil(() => GameHandler.Instance != null && GameHandler.Instance.SettingsHandler != null);

		SetupKeybinds();
	}

	public void OnEnable()
	{
		GM_API.SpawnedInHub += SpawnedInHub;
		GM_API.StartNewRun += StartNewRun;

		// This fails the first time, that's what the Start() coroutine is for.. I'm not even sure that works
		if (GameHandler.Instance?.SettingsHandler == null)
			return;

		SetupKeybinds();
	}

	public void OnDisable()
	{
		GM_API.SpawnedInHub -= SpawnedInHub;
		GM_API.StartNewRun -= StartNewRun;
	}

	void SpawnedInHub()
	{
		/*if (!GM_Hub.isInHub)
			return;*/

		//ApplyItems();

		bCurrentlyInRun = false;
		if (Player.localPlayer.character.restartAction == null ||
			!Player.localPlayer.character.restartAction.GetInvocationList().Contains((Action)PlayerRestart))
		{
			Player.localPlayer.character.restartAction += PlayerRestart;
		}
	}

	void StartNewRun()
	{
		ApplyItems();
		bCurrentlyInRun = true;


		if (GameHandler.Instance == null || GameHandler.Instance.SettingsHandler == null)
			return;

		var setting = GameHandler.Instance.SettingsHandler.GetSetting<ResetItemsTypeSetting>();

		if (setting == null)
			return;

		if (setting.Value != ResetItemsType.ShardRun)
			return;

		items.Clear();
	}

	int lastFrameRestarted = -1;
	void PlayerRestart()
	{
		if (Time.frameCount == lastFrameRestarted)
			return;

		lastFrameRestarted = Time.frameCount;

		ApplyItems();
	}

	public void Update()
	{
		if (!UI_UnlockedItemsScreen.IsOpen)
		{
			return;
		}

		if (resetItemsAction.WasPressedThisFrame())
		{
			RemoveAllItems();
		}

		bool bAdd = addSelectedItemAction.WasPressedThisFrame();
		bool bToggle = toggleItemAction.WasPressedThisFrame();

		if (!bAdd && !bToggle && !bUpdateIcons)
			return;

		UI_ItemIcon selectedIcon = null;

		if (bUpdateIcons)
		{
			foreach (var iconGO in UI_UnlockedItemsScreen.Instance.icons)
			{
				var itemIcon = iconGO.GetComponentInChildren<UI_ItemIcon>();
				if (itemIcon == null)
					continue;

				if (disabledItems.Contains(itemIcon.itemRef))
					itemIcon.icon.color = new Color(0.5f, 0.5f, 0.5f, 1f);
				else
					itemIcon.icon.color = new Color(1f, 1f, 1f, 1f);
			}
		}
		foreach (var iconGO in UI_UnlockedItemsScreen.Instance.icons)
		{
			var itemIcon = iconGO.GetComponentInChildren<UI_ItemIcon>();
			if(itemIcon == null)
				continue;

			var isHovered = itemIcon.GetMember<bool>("isHovered");
			if (!isHovered)
				continue;

			selectedIcon = itemIcon;
			break;
		}

		bUpdateIcons = false;
		if (selectedIcon == null)
		{
			return;
		}

		ItemInstance selectedItem = selectedIcon.itemRef;
		if (selectedItem == null)
		{
			return;
		}

		if (bAdd)
		{
			items.Add(selectedItem);
			ApplyItem(selectedItem);
		}
		else if(bToggle)
		{
			if (disabledItems.Contains(selectedItem))
			{
				disabledItems.Remove(selectedItem);
				selectedIcon.icon.color = new Color(1f, 1f, 1f, 1f);
			}
			else
			{
				disabledItems.Add(selectedItem);
				selectedIcon.icon.color = new Color(0.5f, 0.5f, 0.5f, 1f);
			}

		}
		SaveItems();

	}

	//[Conditional("DEBUG")]
	/*void OnGUI()
	{
		GUILayout.BeginArea(new Rect(10, 10, 400, Screen.height - 20));

		if (items == null)
		{
			GUILayout.Label("items is null");
			GUILayout.EndArea();
			return;
		}

		GUILayout.Label($"items count: {items.Count}");
		for (int i = 0; i < items.Count; i++)
		{
			var item = items[i];
			GUILayout.Label($"items[{i}]: {item.itemName}");
		}

		//GUILayout.Label($"lastFailCase: {lastFailCase}");

		GUILayout.EndArea();
	}*/


	public static void ApplyItems()
	{
		foreach (var item in items)
		{
			if (item == null)
				continue;
			ApplyItem(item);
		}
	}

	public static void ApplyItem(ItemInstance itemInstance)
	{
		if (itemInstance == null)
		{
			return;
		}

		Player.localPlayer.Call("AddItem", itemInstance);
		Player.localPlayer.Call("BoughtItem", itemInstance);
	}

	public static void RemoveAllItems()
	{
		Player.localPlayer.ResetPlayer();
		items.Clear();
		disabledItems.Clear();
		bUpdateIcons = true;

		SaveItems();
	}

	public static void SaveItems()
	{
		Directory.CreateDirectory(Path.GetDirectoryName(savePath));

		var lines = items
			.Where(item => item != null)
			.Select(item => item.itemName)
			.ToArray();

		//foreach (var disabledItem in disabledItems)
		//	lines.Add(disabledItem.itemName + "_off");
		var disabledItemsString = disabledItems
			.Where(item => item != null)
			.Select(item => item.itemName + "_off")
			.ToArray();

		lines = lines.Concat(disabledItemsString).ToArray();
		Debug.Log("ItemPickerUpdater.SaveItems: attempting to dump array " + String.Join("\n",lines));

		File.WriteAllLines(savePath, lines);
		//Debug.Log($"Saved {lines.Length} items to {savePath}");
	}

	public static void LoadItems()
	{
		if (!File.Exists(savePath))
		{
			//Debug.LogWarning("Save file not found: " + savePath);
			return;
		}

		var lines = File.ReadAllLines(savePath);

		foreach (var line in lines)
		{
			// We're marking disabled items by appending the text '_off' to the end. This way, we can get away with almost no special handling for the different states.

			Debug.Log("ItemPickerUpdater.LoadItems: Processing line '" + line + "'");
			bool bDisabled = line.Contains("_off");
			string name = line.Replace("_off", "");
			var match = ItemDatabase.instance.items.FirstOrDefault(item => item.itemName == name);
			if (match != null)
			{
				if (bDisabled)
					disabledItems.Add(match);
				else
					items.Add(match);
			}
			else
			{
				Debug.LogWarning($"[ItemPicker] Item not found in database: {name}");
			}
		}

		//Debug.Log($"Loaded {items.Count} items from {savePath}");
	}

	public static void SetupKeybinds()
	{
		if (GameHandler.Instance?.SettingsHandler == null)
		{
			Debug.LogError($"NO! You tried to call SetupKeybinds() before SettingsHandler was ready");
			return;
		}

		addSelectedItemAction.RemoveAllBindingOverrides();
		addSelectedItemAction.AddBinding(GetKeybindString<KeybindSetting_AddSelectedItem_Keyboard>());
		addSelectedItemAction.AddBinding(GetKeybindString<KeybindSetting_AddSelectedItem_Gamepad>());
		addSelectedItemAction.Enable();

		resetItemsAction.RemoveAllBindingOverrides();
		resetItemsAction.AddBinding(GetKeybindString<KeybindSetting_ResetItems_Keyboard>());
		resetItemsAction.AddBinding(GetKeybindString<KeybindSetting_ResetItems_Gamepad>());
		resetItemsAction.Enable();

		toggleItemAction.RemoveAllBindingOverrides();
		toggleItemAction.AddBinding(GetKeybindString<KeybindSetting_ToggleItem_Keyboard>());
		toggleItemAction.AddBinding(GetKeybindString<KeybindSetting_ToggleItem_Gamepad>());
		toggleItemAction.Enable();
	}

	public static string GetKeybindString<T>() where T : StringSetting
	{
		var setting = GameHandler.Instance?.SettingsHandler.GetSetting<T>();

		if (setting == null)
			return "";

		return setting.Value;
	}
}

public enum ResetItemsType
{
	Never,
	Session,
	ShardRun
}

[HasteSetting]
public class ResetItemsTypeSetting : EnumSetting<ResetItemsType>, IExposedSetting
{
	public override void ApplyValue()
	{
		//Debug.Log($"UnlimitedEnergyTypeSetting apply value {Value}");
	}

	protected override ResetItemsType GetDefaultValue() => ResetItemsType.Never;

	public override List<LocalizedString> GetLocalizedChoices() =>
	[
		new UnlocalizedString("Never"),
		new UnlocalizedString("Session"),
		new UnlocalizedString("Shard Run")
	];

	public LocalizedString GetDisplayName() => new UnlocalizedString("Item Reset Type");
	public string GetCategory() => "Item Picker";
}

[HasteSetting]
public class ResetItemsSetting : ButtonSetting, IExposedSetting
{
	public override void ApplyValue()
	{
		//Debug.Log($"UnlimitedEnergyTypeSetting apply value {Value}");
	}

	public LocalizedString GetDisplayName() => new UnlocalizedString("Item Picker Items");
	public string GetCategory() => "Item Picker";

	public override void OnClicked(ISettingHandler settingHandler)
	{
		ItemPickerUpdater.RemoveAllItems();
	}

	public override string GetButtonText() => "Reset";
}

[HasteSetting]
public class KeybindSetting_AddSelectedItem_Keyboard : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("AddSelectedItem - Keyboard");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "/Keyboard/space";
}

[HasteSetting]
public class KeybindSetting_AddSelectedItem_Gamepad : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("AddSelectedItem - Gamepad");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "<Gamepad>/rightTrigger";
}

[HasteSetting]
public class KeybindSetting_ResetItems_Keyboard : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("ResetItems - Keyboard");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "/Mouse/rightButton";
}

[HasteSetting]
public class KeybindSetting_ResetItems_Gamepad : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("ResetItems - Gamepad");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "<Gamepad>/leftTrigger";
}

[HasteSetting]
public class KeybindSetting_ToggleItem_Keyboard : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("ToggleItem - Keyboard");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "/Keyboard/e";
}

[HasteSetting]
public class KeybindSetting_ToggleItem_Gamepad : StringSetting, IExposedSetting
{
	public LocalizedString GetDisplayName() => new UnlocalizedString("ToggleItem - Gamepad");
	public string GetCategory() => "Item Picker";
	public override void ApplyValue() => ItemPickerUpdater.SetupKeybinds();
	protected override string GetDefaultValue() => "<Gamepad>/rightShoulder";
}