using com.ootii.Messages;
using Consts;
using UnityEngine;
using UnityEngine.UI;

public class UIE_CollectionSlot : MonoBehaviour
{
    [SerializeField]
    private Image WeaponImg;

    [SerializeField]
    private Image[] starImg;

    [SerializeField]
    private Button btn;

    [SerializeField]
    private Image lockImg; // 자물쇠 이미지

    [SerializeField]
    private Color silhouetteColor = new Color(0f, 0f, 0f, 1f); // 실루엣 색상

    private int id = 0;
    private Sprite originalSprite;

    public void Setup(Table_Weapon data)
    {
        this.id = data.code;
        DebugMgr.Log("data.code: " + data.code);
        
        // 원본 스프라이트 저장
        originalSprite = Resources.Load<Sprite>(data.weapon_img);
        WeaponImg.sprite = originalSprite;

        UpdateUI();
    }

    private void UpdateUI()
    {
        // 모든 별 이미지를 먼저 비활성화
        foreach (var star in starImg)
        {
            star.gameObject.SetActive(false);
        }

        if(DataMgr.Inst.TryGetWeaponData(id, out WeaponData data))
        {
            DebugMgr.Log($"무기 {id}의 별 정보: 1성={data.dicScore[eScore.one_star]}, 2성={data.dicScore[eScore.two_star]}, 3성={data.dicScore[eScore.three_star]}");
            
            // 각 별 조건을 독립적으로 확인하고 표시
            if (data.dicScore[eScore.one_star])
            {
                starImg[0].gameObject.SetActive(true);
            }
            if (data.dicScore[eScore.two_star])
            {
                starImg[1].gameObject.SetActive(true);
            }
            if (data.dicScore[eScore.three_star])
            {
                starImg[2].gameObject.SetActive(true);
            }

            // 3성을 모두 획득했는지 확인
            bool isFullyUnlocked = data.dicScore[eScore.one_star] && 
                                 data.dicScore[eScore.two_star] && 
                                 data.dicScore[eScore.three_star];

            // 버튼 상호작용 설정
            btn.interactable = isFullyUnlocked;

            // 이미지 색상 설정
            WeaponImg.color = isFullyUnlocked ? Color.white : silhouetteColor;

            // 자물쇠 이미지 표시 설정
            lockImg.gameObject.SetActive(!isFullyUnlocked);
        }
    }
}
