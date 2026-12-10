using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LitJson;

public class UICharacterSelectPopup : UIPopup
{
    // 슬롯 수 = 최대 생성 수
    [SerializeField] UICharacterSlotItem[] slots = null;
    [SerializeField] Button startButton = null;

    List<JsonData> characters = new();
    int selectedIndex = -1;

    // 선택한 캐릭터 행 (uuid, inDate, nickname)
    public Action<JsonData> OnStart = null;

    public override void Init()
    {
        base.Init();
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].Button.onClick.AddListener(() => OnClickSlot(index));
        }
        startButton.onClick.AddListener(OnClickStartButton);
    }

    public override void Setup()
    {
        base.Setup();
        LoadCharacterList(-1);
    }

    // 캐릭터 선택 전에는 닫지 않음
    public override void OnClickBackButton() { }

    // _selectIndex : 갱신 후 선택할 슬롯 (-1 : 선택 없음)
    void LoadCharacterList(int _selectIndex)
    {
        GameManager.Instance.UISystemScene.ShowSmallLoadingPanel();
        BackendManager.Instance.BackendLogin.GetCharacterList(callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            // 먼저 생성된 캐릭터가 왼쪽 (inDate 는 ISO 시각 문자열)
            JsonData rows = callback.GetReturnValuetoJSON()["characters"];
            characters.Clear();
            for (int i = 0; i < rows.Count; i++)
                characters.Add(rows[i]);
            characters.Sort((a, b) => string.CompareOrdinal(a["inDate"].ToString(), b["inDate"].ToString()));
            if (characters.Count > slots.Length)
                characters.RemoveRange(slots.Length, characters.Count - slots.Length);

            LoadJobTiers(0, () =>
            {
                GameManager.Instance.UISystemScene.CloseSmallLoadingPanel();
                for (int i = 0; i < slots.Length; i++)
                    slots[i].Setup(i < characters.Count ? characters[i] : null);
                Select(_selectIndex);
            });
        });
    }

    // 선택 전에는 그 캐릭터의 게임 정보를 못 읽어, 하나씩 접속해 전직 단계를 기기에 남김 (시작할 때 고른 캐릭터로 다시 접속)
    // 프로필은 저장 슬롯 2행이고 전직 단계는 줄지 않아 큰 값이 현재 값
    void LoadJobTiers(int _index, Action _onComplete)
    {
        if (_index >= characters.Count)
        {
            _onComplete();
            return;
        }

        string inDate = characters[_index]["inDate"].ToString();
        BackendManager.Instance.BackendLogin.SelectCharacter(characters[_index]["uuid"].ToString(), inDate, selectCallback =>
        {
            if (!selectCallback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(selectCallback);
                return;
            }

            BackendManager.Instance.BackendGameData.GetMyData(nameof(UserProfileData), dataCallback =>
            {
                if (!dataCallback.IsSuccess())
                {
                    BackendManager.Instance.BackendError.ShowErrPopup(dataCallback);
                    return;
                }

                JsonData rows = dataCallback.FlattenRows();
                int jobTier = 0;
                for (int i = 0; i < rows.Count; i++)
                    jobTier = Math.Max(jobTier, GameUtils.GameUtils.TryParse<int>("JobTier", rows[i]));
                PlayerPrefs.SetInt(CharacterAura.JobTierKey(inDate), jobTier);
                LoadJobTiers(_index + 1, _onComplete);
            });
        });
    }

    void Select(int _index)
    {
        selectedIndex = _index;
        for (int i = 0; i < slots.Length; i++)
            slots[i].SetSelected(i == _index);
    }

    void OnClickSlot(int _index)
    {
        if (_index < characters.Count)
        {
            Select(_index);
            return;
        }

        // 빈 슬롯 : 생성 후 새 캐릭터(가장 최근 = 맨 오른쪽) 선택
        PopupManager.Instance.ShowPopup<UICharacterCreatePopup>().OnCreated = () => LoadCharacterList(characters.Count);
    }

    void OnClickStartButton()
    {
        if (selectedIndex < 0)
        {
            GameManager.Instance.UISystemScene.ShowToastMessagePanel(StringManager.Instance.GetStringText("Msg_SelectCharacter"));
            return;
        }

        JsonData character = characters[selectedIndex];
        PopupManager.Instance.ClosePopup(this);
        Action<JsonData> action = OnStart;
        OnStart = null;
        action?.Invoke(character);
    }
}
