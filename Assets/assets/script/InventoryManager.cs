using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    [Header("Inventory")]
    public int itemCount = 40;

    [Header("Scene References")]
    public Transform content;
    public GameObject slotPrefab;
    public GameObject inventoryPanel;

    [Header("Start State")]
    public bool startHidden = false;

    [Header("Items")]
    public List<InventoryItem> items = new List<InventoryItem>();

    private bool slotsGenerated = false;

    private void Start()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(!startHidden);

        GenerateSlots();
    }

    public void GenerateSlots()
    {
        if (slotsGenerated)
            return;

        if (content == null || slotPrefab == null)
        {
            Debug.LogWarning("InventoryManager: Content or Slot Prefab is not assigned.");
            return;
        }

        slotsGenerated = true;

        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        int count = Mathf.Max(0, itemCount);
        for (int i = 0; i < count; i++)
        {
            InventoryItem item = GetItem(i);
            string displayName = GetDisplayName(item);
            GameObject slot = Instantiate(slotPrefab, content);
            slot.name = "Slot " + (i + 1) + " - " + displayName;
            FillSlot(slot, item);
        }
    }

    private InventoryItem GetItem(int index)
    {
        if (items == null || items.Count == 0)
            return null;

        return items[index % items.Count];
    }

    private string GetDisplayName(InventoryItem item)
    {
        if (item != null && !string.IsNullOrWhiteSpace(item.itemName))
            return item.itemName;

        return "Empty";
    }

    private void FillSlot(GameObject slot, InventoryItem item)
    {
        TextMeshProUGUI label = slot.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
            label.text = GetDisplayName(item);

        Image slotImage = slot.GetComponent<Image>();
        if (slotImage == null)
            return;

        if (item != null && item.icon != null)
        {
            slotImage.sprite = item.icon;
            slotImage.color = item.iconColor;
        }
    }

    public void ToggleInventory()
    {
        if (inventoryPanel == null)
        {
            Debug.LogWarning("InventoryManager: Inventory Panel is not assigned.");
            return;
        }

        inventoryPanel.SetActive(!inventoryPanel.activeSelf);
    }
}
