
using UnityEngine;
using System;
using System.Collections.Generic;

public class Daily_Shop_System : MonoBehaviour
{
    [Header("Shop Items")]
    [SerializeField] private Shop_item[] shop_slot_items_daily;

    [Header("Fallback Item")]
    [SerializeField] private Shop_item fallback_shop_item;

    [Header("Shop Slots")]
    [SerializeField] private GameObject[] shop_slots_go;

    [Header("Settings")]
    [SerializeField] private int total_shop_slots = 3;

    private const string LAST_SHOP_DATE_KEY = "LastShopDate";
    private const string SLOT_KEY = "DailyShopSlot_";

    private Shop_item[] current_shop_items;

    private void Start()
    {
        current_shop_items = new Shop_item[total_shop_slots];

        CheckDailyShop();

        InvokeRepeating(nameof(CheckDailyShop), 30f, 30f);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            CheckDailyShop();
    }

    private void CheckDailyShop()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");

        string lastShopDate = PlayerPrefs.GetString(
            LAST_SHOP_DATE_KEY, ""
        );

        if (today != lastShopDate)
        {
            GenerateDailyShop();

            PlayerPrefs.SetString(LAST_SHOP_DATE_KEY, today);
            PlayerPrefs.Save();
        }
        else
        {
            GenerateDailyShopFromSavedItems();
        }
    }

    private void GenerateDailyShop()
    {
        List<Shop_item> availableItems = new List<Shop_item>();

        Debug.Log("GENERATING NEW SHOP");

        Debug.Log("Available Items: " + availableItems.Count);

        for (int i = 0; i < total_shop_slots; i++)
        {
            int savedIndex = PlayerPrefs.GetInt("DailyShopSlot_" + i, -1);

            Debug.Log($"Previous Saved Slot {i}: {savedIndex}");
        }

        foreach (Shop_item item in shop_slot_items_daily)
        {
            if (item != null && !availableItems.Contains(item))
            {
                availableItems.Add(item);
            }
        }

        // Barajar la lista (Fisher-Yates).
        for (int i = availableItems.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);

            Shop_item temp = availableItems[i];
            availableItems[i] = availableItems[randomIndex];
            availableItems[randomIndex] = temp;
        }

        // Inicializar los slots.
        for (int i = 0; i < total_shop_slots; i++)
        {
            int savedIndex = -1;

            if (i < availableItems.Count)
            {
                current_shop_items[i] = availableItems[i];

                savedIndex = Array.IndexOf(
                    shop_slot_items_daily,
                    availableItems[i]
                );
            }
            else
            {
                current_shop_items[i] = fallback_shop_item;
            }

            PlayerPrefs.SetInt(SLOT_KEY + i, savedIndex);

            InitializeShopSlot(i, current_shop_items[i]);
        }

        PlayerPrefs.Save();

        Debug.Log("Daily Shop generated!");
    }

    private void GenerateDailyShopFromSavedItems()
    {
        for (int i = 0; i < total_shop_slots; i++)
        {
            int savedIndex = PlayerPrefs.GetInt(SLOT_KEY + i, -1);

            if (savedIndex >= 0 &&
                savedIndex < shop_slot_items_daily.Length &&
                shop_slot_items_daily[savedIndex] != null)
            {
                current_shop_items[i] =
                    shop_slot_items_daily[savedIndex];
            }
            else
            {
                current_shop_items[i] = fallback_shop_item;
            }

            InitializeShopSlot(i, current_shop_items[i]);
        }
    }

    private void InitializeShopSlot(int index, Shop_item item)
    {
        if (index >= shop_slots_go.Length ||
            shop_slots_go[index] == null)
            return;

        Shop_slot slot =
            shop_slots_go[index].GetComponent<Shop_slot>();

        if (slot == null)
        {
            Debug.LogWarning(
                $"No Shop_slot component found on: {shop_slots_go[index].name}"
            );

            return;
        }

        slot.InitializeSlot(item);

        Debug.Log($"Shop Slot {index}: {item.name}");
    }
}
