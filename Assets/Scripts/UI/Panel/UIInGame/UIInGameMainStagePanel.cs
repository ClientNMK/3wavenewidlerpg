using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameUtils;

// 스테이지 제목(WORLD n / DUNGEON + 이름·스테이지), 스테이지 이동/보스 도전 버튼, 보스 도전·던전 중 게이지(몬스터 이름·체력)·제한 시간, 던전 중 나가기 버튼(보스 도전 버튼 자리)
public class UIInGameMainStagePanel : UIPanel
{
    [SerializeField] TMP_Text worldText = null;
    [SerializeField] TMP_Text titleText = null;
    // 보스 도전·던전 중에만 표시
    [SerializeField] GameObject gaugePanel = null;
    [SerializeField] TMP_Text gaugeNameText = null;
    [SerializeField] Image gaugeImage = null;
    [SerializeField] TMP_Text gaugeText = null;
    [SerializeField] Button stageButton = null;

    // 버튼 아래 평소 "보스 도전" 글자, 보스 도전 중에는 연속 도전 ON / OFF
    [Header("BossChallenge")]
    [SerializeField] Button bossChallengeButton = null;
    [SerializeField] GameObject bossChallengeLabel = null;
    [SerializeField] GameObject autoOnObject = null;
    [SerializeField] GameObject autoOffObject = null;

    [Header("Dungeon")]
    [SerializeField] Button exitButton = null;

    [Header("TimePanel")]
    [SerializeField] GameObject timePanel = null;
    [SerializeField] Image timeGaugeImage = null;
    [SerializeField] TMP_Text timeText = null;

    public override void Init()
    {
        base.Init();
        stageButton.onClick.AddListener(() => PopupManager.Instance.ShowPopup<UIInGameStageMovePopup>());
        bossChallengeButton.onClick.AddListener(OnClickBossChallengeButton);
        exitButton.onClick.AddListener(OnClickExitButton);
        SetActiveBossPanel(false);
    }

    // 일반 스테이지 : 보스 연속 도전 시작, 몬스터를 치우고 암전 중 보스 스테이지로 (사망 후 재시작·암전 중 제외). 보스 도전 중 : 연속 도전 켜기/끄기 (끄면 이번 보스 뒤 일반 스테이지로)
    void OnClickBossChallengeButton()
    {
        InGameMapManager mapManager = InGameMapManager.Instance;
        if (InGameManager.Instance.CurInGameType == InGameType.Stage_Boss)
        {
            mapManager.IsAutoBossChallenge = !mapManager.IsAutoBossChallenge;
            SetBossChallengeButton(true);
            return;
        }

        InGameController controller = InGameManager.Instance.CurController;
        if (!controller.isStartGame)
            return;

        controller.StopBattle();
        InGameCharacterManager.Instance.ReleaseAllMonsters();
        mapManager.IsAutoBossChallenge = true;
        InGameManager.Instance.UIInGameScene.FadeInOut(() => mapManager.MoveInGameStage(InGameType.Stage_Boss), null, true);
    }

    // 던전 포기 : 결과가 나기 전에만. 보상·입장권 소모 없이 암전 중 스테이지로 (몬스터를 치워 암전 중 승패가 나지 않게)
    void OnClickExitButton()
    {
        InGameController controller = InGameManager.Instance.CurController;
        if (!controller.isStartGame)
            return;

        controller.StopBattle();
        InGameCharacterManager.Instance.ReleaseAllMonsters();
        InGameManager.Instance.UIInGameScene.FadeInOut(() => InGameMapManager.Instance.MoveInGameStage(InGameType.Stage_Normal));
    }

    public override void Setup()
    {
        base.Setup();
        // 월드 이름 + 월드-스테이지 (던전은 던전 이름 + 단계)
        StringManager stringManager = StringManager.Instance;
        StageData stageData = InGameMapManager.Instance.StageData;
        DungeonData dungeonData = InGameMapManager.Instance.DungeonData;
        string worldName = stringManager.GetStringText(InGameMapManager.Instance.WorldData.TextCode_Name);
        string step = dungeonData != null ? stringManager.GetStringText("Msg_DungeonStep", dungeonData.Step) : $"{stageData.World_Id}-{stageData.Stage_Number}";
        worldText.text = dungeonData != null ? stringManager.GetStringText("Name_DungeonLabel") : stringManager.GetStringText("Msg_WorldLabel", stageData.World_Id);
        titleText.text = $"{worldName}  {step}";
        bossChallengeButton.gameObject.SetActive(dungeonData == null);
        exitButton.gameObject.SetActive(dungeonData != null);
    }

    void SetBossChallengeButton(bool _isBoss)
    {
        bool isAuto = InGameMapManager.Instance.IsAutoBossChallenge;
        bossChallengeLabel.SetActive(!_isBoss);
        autoOnObject.SetActive(_isBoss && isAuto);
        autoOffObject.SetActive(_isBoss && !isAuto);
    }

    // 보스 도전·던전 중 : 게이지를 그 몬스터의 체력으로 사용
    public void SetGaugePanel(MonsterBase _monster) => SetGaugePanel(StringManager.Instance.GetStringText(_monster.MonsterData.TextCode_Name), _monster);

    // 공성전 성문 등 몬스터가 아닌 대상
    public void SetGaugePanel(string _name, CharacterBase _character)
    {
        gaugeNameText.text = _name;
        gaugeImage.fillAmount = (float)BigDouble.DivideToDouble(_character.Hp, _character.MaxHp);
        gaugeText.text = $"{_character.Hp.ToCurrencyString()} / {_character.MaxHp.ToCurrencyString()}";
    }

    public void SetTimePanel(float _curValue, float _maxValue)
    {
        timeGaugeImage.fillAmount = _curValue / _maxValue;
        timeText.text = $"{_curValue:0.0}s";
    }

    public void SetActiveBossPanel(bool _active)
    {
        gaugePanel.SetActive(_active);
        timePanel.SetActive(_active);
        SetBossChallengeButton(_active);
    }
}
