using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LitJson;
using BackEnd;

// 저장 원자성 : 변경된 테이블을 반대 Slot 행에 기록(트랜잭션 여러 개 가능) → 전부 성공하면 UserSaveMeta 1행 갱신으로 커밋.
// 커밋 전에 실패/종료되면 기존 Slot 이 그대로 유효하므로 일부만 저장된 상태가 로드되지 않음.
public class UserManager : Singleton<UserManager>
{
    // 뒤끝 트랜잭션 최대 작업 수
    const int MaxTransactionCount = 10;
    const float AutoSaveInterval = 60f;
    // 컬럼 : 테이블명, 값 : 커밋된 Slot
    const string MetaTableName = "UserSaveMeta";

    public UserInfo UserInfo;

    [Header("==== UserData ====")]
    public UserProfileData UserProfileData;
    public UserGoodsData UserGoodsData;
    public UserSkillData UserSkillData;
    public UserSummonData UserSummonData;
    public UserGrowthData UserGrowthData;
    public UserRelicData UserRelicData;
    public UserDungeonData UserDungeonData;
    public UserEquipmentData UserEquipmentData;
    public UserShopData UserShopData;
    public UserMissionData UserMissionData;
    public UserPassData UserPassData;
    public UserCraftData UserCraftData;

    List<UserDataBase> userDataList;
    HashSet<UserDataBase> dirtyDataSet = new();

    public int CurLoadCount { get; private set; } = 0;
    public int MaxLoadCount { get { return userDataList.Count; } }

    float autoSaveTime = 0f;
    bool isLoaded = false;

    string metaInDate = null;
    bool isSaving = false;
    bool isSaveRequested = false;
    // 커밋 응답 실패 시 서버 반영 여부를 알 수 없으므로 다음 저장 전에 서버 Slot 을 다시 읽음
    bool isMetaUnknown = false;
    // 저장 완료 콜백 (진행 중인 저장 / 다음 저장 대기)
    Action<bool> onSaving = null;
    Action<bool> onSaveRequested = null;

    protected override void Awake()
    {
        base.Awake();
        ResetUserData();
    }

    // 캐릭터를 바꿀 때도 : 이전 캐릭터 값이 다음 캐릭터의 빈 행에 들어가지 않게 처음 값으로 (데이터 이벤트 구독도 함께 끊김)
    public void ResetUserData()
    {
        UserInfo = new();
        UserProfileData = new();
        UserGoodsData = new();
        UserSkillData = new();
        UserSummonData = new();
        UserGrowthData = new();
        UserRelicData = new();
        UserDungeonData = new();
        UserEquipmentData = new();
        UserShopData = new();
        UserMissionData = new();
        UserPassData = new();
        UserCraftData = new();
        userDataList = new() { UserProfileData, UserGoodsData, UserSkillData, UserSummonData, UserGrowthData, UserRelicData,
            UserDungeonData, UserEquipmentData, UserShopData, UserMissionData, UserPassData, UserCraftData };
        foreach (var data in userDataList)
            data.Init();
        dirtyDataSet.Clear();
        autoSaveTime = 0f;
        isLoaded = false;
        metaInDate = null;
        isMetaUnknown = false;
    }

    public void LoadAllUserData(Action _onProgress, Action _onComplete)
    {
        StartCoroutine(CoLoadAllUserData(_onProgress, _onComplete));
    }

    IEnumerator CoLoadAllUserData(Action _onProgress, Action _onComplete)
    {
        CurLoadCount = 0;

        JsonData metaRow = null;
        bool isMetaLoaded = false;
        BackendManager.Instance.BackendGameData.GetMyData(MetaTableName, callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            JsonData rows = callback.FlattenRows();
            if (rows.Count > 0)
            {
                metaRow = rows[0];
                metaInDate = metaRow["inDate"].ToString();
            }
            isMetaLoaded = true;
        });
        yield return new WaitUntil(() => isMetaLoaded);

        foreach (UserDataBase userData in userDataList)
            LoadUserData(userData, metaRow, _onProgress);
        yield return new WaitUntil(() => CurLoadCount >= MaxLoadCount);

        // 신규 유저 : 모든 Slot 행 생성 후 메타 생성 (메타가 있으면 모든 행이 존재함)
        if (metaRow == null)
        {
            Param param = new Param();
            foreach (UserDataBase userData in userDataList)
                param.Add(userData.tableName, 0);

            bool isInserted = false;
            BackendManager.Instance.BackendGameData.InsertGameData(MetaTableName, param, callback =>
            {
                if (!callback.IsSuccess())
                {
                    BackendManager.Instance.BackendError.ShowErrPopup(callback);
                    return;
                }
                metaInDate = callback.GetInDate();
                isInserted = true;
            });
            yield return new WaitUntil(() => isInserted);
        }

        isLoaded = true;
        _onComplete?.Invoke();
    }

    void LoadUserData(UserDataBase _userData, JsonData _metaRow, Action _onProgress)
    {
        BackendManager.Instance.BackendGameData.GetMyData(_userData.tableName, callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            _userData.Slot = _metaRow != null ? GameUtils.GameUtils.TryParse<int>(_userData.tableName, _metaRow) : 0;
            _userData.owner_inDate = UserInfo.inDate;

            JsonData rows = callback.FlattenRows();
            for (int i = 0; i < rows.Count; i++)
            {
                int slot = GameUtils.GameUtils.TryParse<int>("Slot", rows[i]);
                _userData.inDates[slot] = rows[i]["inDate"].ToString();
                if (_metaRow != null && slot == _userData.Slot)
                    _userData.SetData(rows[i]);
            }
            InsertEmptySlots(_userData, _onProgress);
        });
    }

    // 없는 Slot 행을 기본값으로 생성 (신규 유저, 생성 도중 종료된 경우)
    void InsertEmptySlots(UserDataBase _userData, Action _onProgress)
    {
        int slot = Array.IndexOf(_userData.inDates, null);
        if (slot < 0)
        {
            CurLoadCount++;
            _onProgress?.Invoke();
            return;
        }

        Param param = _userData.GetParam();
        param.Add("Slot", slot);
        BackendManager.Instance.BackendGameData.InsertGameData(_userData.tableName, param, callback =>
        {
            if (!callback.IsSuccess())
            {
                BackendManager.Instance.BackendError.ShowErrPopup(callback);
                return;
            }

            _userData.inDates[slot] = callback.GetInDate();
            InsertEmptySlots(_userData, _onProgress);
        });
    }

    // 변경된 데이터 등록 → 자동 저장 주기 또는 SaveUserDatasImmediately 호출 시 저장
    public void AddSaveUserData(UserDataBase _userData)
    {
        dirtyDataSet.Add(_userData);
    }

    // _onComplete : 커밋까지 끝나면 true, 실패하면 false
    public void SaveUserDatasImmediately(Action<bool> _onComplete = null)
    {
        if (!isLoaded)
        {
            _onComplete?.Invoke(true);
            return;
        }

        autoSaveTime = 0f;
        UserProfileData.LastSaveTimestamp = TimeManager.Instance.GetCurrentTimeStamp();
        dirtyDataSet.Add(UserProfileData);
        onSaveRequested += _onComplete;

        // 저장은 한 번에 하나씩 (진행 중이면 끝난 뒤 이어서 저장)
        if (isSaving)
        {
            isSaveRequested = true;
            return;
        }
        isSaving = true;
        onSaving = onSaveRequested;
        onSaveRequested = null;

        if (!isMetaUnknown)
        {
            WriteDirtyDatas();
            return;
        }

        BackendManager.Instance.BackendGameData.GetMyData(MetaTableName, callback =>
        {
            if (!callback.IsSuccess())
            {
                EndSave(false);
                return;
            }

            JsonData metaRow = callback.FlattenRows()[0];
            foreach (UserDataBase userData in userDataList)
                userData.Slot = GameUtils.GameUtils.TryParse<int>(userData.tableName, metaRow);
            isMetaUnknown = false;
            WriteDirtyDatas();
        });
    }

    void WriteDirtyDatas()
    {
        List<UserDataBase> saveList = new(dirtyDataSet);
        dirtyDataSet.Clear();

        // 현재 값 스냅샷을 반대 Slot 행에 기록
        List<TransactionValue> transactions = saveList.ConvertAll(x => TransactionValue.SetUpdateV2(x.tableName, x.inDates[1 - x.Slot], x.owner_inDate, x.GetParam()));
        WriteTransactions(saveList, transactions, 0);
    }

    void WriteTransactions(List<UserDataBase> _saveList, List<TransactionValue> _transactions, int _index)
    {
        if (_index >= _transactions.Count)
        {
            Commit(_saveList);
            return;
        }

        int count = Mathf.Min(MaxTransactionCount, _transactions.Count - _index);
        BackendManager.Instance.BackendGameData.TransactionWrite(_transactions.GetRange(_index, count), callback =>
        {
            if (!callback.IsSuccess())
            {
                OnSaveFailed(_saveList);
                return;
            }
            WriteTransactions(_saveList, _transactions, _index + count);
        });
    }

    void Commit(List<UserDataBase> _saveList)
    {
        Param param = new Param();
        foreach (UserDataBase userData in userDataList)
            param.Add(userData.tableName, _saveList.Contains(userData) ? 1 - userData.Slot : userData.Slot);

        BackendManager.Instance.BackendGameData.UpdateGameData(MetaTableName, metaInDate, UserInfo.inDate, param, callback =>
        {
            if (!callback.IsSuccess())
            {
                isMetaUnknown = true;
                OnSaveFailed(_saveList);
                return;
            }

            _saveList.ForEach(x => x.Slot = 1 - x.Slot);
            EndSave(true);
        });
    }

    // 다음 저장에 다시 포함
    void OnSaveFailed(List<UserDataBase> _saveList)
    {
        _saveList.ForEach(x => dirtyDataSet.Add(x));
        EndSave(false);
    }

    void EndSave(bool _isSuccess)
    {
        isSaving = false;
        Action<bool> onComplete = onSaving;
        onSaving = null;

        if (isSaveRequested && _isSuccess)
        {
            isSaveRequested = false;
            SaveUserDatasImmediately();
        }
        else if (isSaveRequested)
        {
            // 실패 시 대기 중인 저장도 실패 처리 (자동 저장에서 재시도)
            isSaveRequested = false;
            Action<bool> onRequested = onSaveRequested;
            onSaveRequested = null;
            onRequested?.Invoke(false);
        }
        onComplete?.Invoke(_isSuccess);
    }

    // 인스펙터에서 수치를 바꾸면 전부 다음 저장에 포함
    void OnValidate()
    {
        if (isLoaded)
            dirtyDataSet.UnionWith(userDataList);
    }

    void Update()
    {
        if (!isLoaded)
            return;

        autoSaveTime += Time.unscaledDeltaTime;
        if (autoSaveTime >= AutoSaveInterval)
            SaveUserDatasImmediately();
    }
}
