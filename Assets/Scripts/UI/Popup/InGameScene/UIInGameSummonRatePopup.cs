using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 장비 소환 확률 정보 (시안 B) : 종류 탭, ◀ 소환 Lv ▶ (지금 레벨이면 '현재'), 등급 비율 막대, 등급마다 접고 펴는 줄 (그 등급 장비 4종 확률). 한 번에 한 등급만 펼침
public class UIInGameSummonRatePopup : UIPopup
{
    [SerializeField] Button closeButton = null;
    [SerializeField] Button[] tabButtons = null;
    [SerializeField] GameObject[] tabOnObjects = null;
    [SerializeField] Button prevButton = null;
    [SerializeField] Button nextButton = null;
    [SerializeField] TMP_Text levelText = null;
    [SerializeField] GameObject currentObject = null;
    // 등급 순 (일반 ~ 초월). 막대 폭을 확률만큼 나눔
    [SerializeField] RectTransform barTransform = null;
    [SerializeField] Image[] barImages = null;
    [SerializeField] UIInGameSummonRateGrade[] grades = null;

    SummonType summonType = SummonType.Weapon;
    int level = 1;
    int openGrade = -1;

    public override void Init()
    {
        base.Init();
        closeButton.onClick.AddListener(OnClickBackButton);
        for (int i = 0; i < tabButtons.Length; i++)
        {
            SummonType type = (SummonType)(i + 1);
            tabButtons[i].onClick.AddListener(() => Show(type));
        }
        prevButton.onClick.AddListener(() => ChangeLevel(-1));
        nextButton.onClick.AddListener(() => ChangeLevel(1));
        for (int i = 0; i < grades.Length; i++)
        {
            int grade = i;
            grades[i].Button.onClick.AddListener(() =>
            {
                openGrade = openGrade == grade ? -1 : grade;
                Refresh();
            });
        }
    }

    // 그 종류의 지금 소환 레벨부터
    public void Show(SummonType _type)
    {
        summonType = _type;
        level = ItemManager.Instance.GetSummonLevelData(_type).Summon_Level;
        openGrade = -1;
        Refresh();
    }

    void ChangeLevel(int _add)
    {
        level = Mathf.Clamp(level + _add, 1, ItemManager.Instance.GetSummonMaxLevel(summonType));
        Refresh();
    }

    void Refresh()
    {
        ItemManager itemManager = ItemManager.Instance;
        for (int i = 0; i < tabOnObjects.Length; i++)
            tabOnObjects[i].SetActive(i == (int)summonType - 1);
        levelText.text = StringManager.Instance.GetStringText("Msg_SummonLevel", level);
        currentObject.SetActive(level == itemManager.GetSummonLevelData(summonType).Summon_Level);

        Dictionary<int, float> itemRates = new();
        float[] gradeRates = new float[grades.Length];
        foreach (SummonRateData rate in itemManager.GetSummonRates(summonType, level))
        {
            itemRates[rate.Item_Id] = rate.Rate;
            gradeRates[DataManager.Instance.EquipmentData.GetData(rate.Item_Id).Grade - 1] += rate.Rate;
        }

        float width = barTransform.rect.width;
        float x = 0f;
        for (int i = 0; i < barImages.Length; i++)
        {
            float w = width * gradeRates[i] / 100f;
            barImages[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
            barImages[i].rectTransform.sizeDelta = new Vector2(w, barImages[i].rectTransform.sizeDelta.y);
            x += w;
        }

        List<EquipmentData> datas = itemManager.GetEquipmentDatas((EquipType)summonType);
        for (int i = 0; i < grades.Length; i++)
        {
            List<EquipmentData> gradeDatas = datas.FindAll(d => d.Grade == i + 1);
            grades[i].Setup(gradeRates[i], gradeDatas, gradeDatas.ConvertAll(d => itemRates.GetValueOrDefault(d.Data_Id)), i == openGrade);
        }
    }
}
