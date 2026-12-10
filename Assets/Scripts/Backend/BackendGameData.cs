using System;
using System.Collections.Generic;
using BackEnd;

public class BackendGameData
{
    // 유저 데이터는 슬롯 행 2개
    public void GetMyData(string _tableName, Action<BackendReturnObject> _onComplete)
    {
        SendQueue.Enqueue(Backend.GameData.GetMyData, _tableName, new Where(), 2, callback => _onComplete?.Invoke(callback));
    }

    public void InsertGameData(string _tableName, Param _param, Action<BackendReturnObject> _onComplete)
    {
        SendQueue.Enqueue(Backend.GameData.Insert, _tableName, _param, callback => _onComplete?.Invoke(callback));
    }

    public void UpdateGameData(string _tableName, string _inDate, string _ownerInDate, Param _param, Action<BackendReturnObject> _onComplete)
    {
        SendQueue.Enqueue(Backend.GameData.UpdateV2, _tableName, _inDate, _ownerInDate, _param, callback => _onComplete?.Invoke(callback));
    }

    public void TransactionWrite(List<TransactionValue> _transactionList, Action<BackendReturnObject> _onComplete)
    {
        SendQueue.Enqueue(Backend.GameData.TransactionWriteV2, _transactionList.ToArray(), callback => _onComplete?.Invoke(callback));
    }
}
