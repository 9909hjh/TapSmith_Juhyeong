using Consts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;

public class Page_Armory : Page_Menu
{
    [Header("== Page_Armory =="), SerializeField]
    private RectTransform slotGrid;

    [SerializeField]
    private GameObject datailPanel;

    [SerializeField]
    private Text detailNameTxt, detailDescTxt;

    [SerializeField]
    private Image detailIcon;

    private GameObject slotPrefab;

    private void Awake()
    {
        OnInitialize();
    }

    public override void OnInitialize()
    {
        slotPrefab = Util.FindChildGameObj(slotGrid.gameObject, "UIE_CollectionSlot");
        slotPrefab.SetActive(false);

        //Dispatcher.Add(eMsg.OnUpdateLocale, UpdateArmorySlot);
        StartCoroutine(Init());
    }

    private void OnDestroy()
    {
        //Dispatcher.Remove(eMsg.OnUpdateLocale, UpdateArmorySlot);
    }

    private IEnumerator Init()
    {
        yield return new WaitUntil(() => AppInst.IsInitialize && DataMgr.Inst.IsLoadComplete && TableMgr.Inst.IsLoadComplete);

        foreach (var table in TableMgr.Inst.DicWeapon.Values)
        {
            var slot = Instantiate(slotPrefab, slotGrid.transform).GetComponent<UIE_CollectionSlot>();
            slot.gameObject.SetActive(true);
            slot.Setup(table);
            slot.GetComponent<Button>().onClick.RemoveAllListeners();
            slot.GetComponent<Button>().onClick.AddListener(() => OnClick_Slot(table.code));
        }
    }

    private void OnClick_Slot(int id)
    {
        DebugMgr.Log("OnClick_Slot: " + id);
        datailPanel.SetActive(true);

        if (TableMgr.Inst.TryGet_Weapon(id, out var data))
        {
            detailNameTxt.text = TableMgr.Inst.GetLocalString(data.weapon_name);
            detailDescTxt.text = TableMgr.Inst.GetLocalString(data.weapon_desc);
            detailIcon.sprite = Resources.Load<Sprite>(data.weapon_img);
        }
    }

    // private void UpdateShopSlot(IMessage msg)
    // {
    //     foreach (var item in shopSlots)
    //         item.UpdateLocale();
    // }

    public void ChangeCategory(int idx)
    {
        //SoundMgr.Inst.PlaySfx(eSfx.PaperFlip);
    }
}
