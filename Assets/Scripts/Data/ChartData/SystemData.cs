using System;
using System.Collections.Generic;
using LitJson;

// SystemChart (System_Id, System_Values : 배열은 콤마). 쓰는 키만 필드로, 최초 접근 시 파싱
public class SystemData
{
    // 뽑기 종류별 : 버튼 횟수, 버튼 다이아 비용, 소환권 Id
    public Dictionary<SummonType, int[]> Summon_Number = new();
    public Dictionary<SummonType, double[]> Summon_Cost = new();
    public Dictionary<SummonType, int> Summon_Ticket = new();
    // 패스 종류별 프리미엄 가격 (원)
    public Dictionary<PassType, double> Pass_Price = new();
    // 길드 : 만들기 비용, 최대 인원, 레벨별 누적 경험치(1레벨 = 0), 출석 보상(길드 코인, 길드 경험치),
    // 기부 종류(골드, 보석)별 비용·보상(길드 코인, 길드 경험치)·하루 횟수
    public RewardData Guild_Create_Cost;
    public int Guild_Max_Member;
    public double[] Guild_Level_Exp;
    public double[] Guild_Attend_Reward;
    public RewardData[] Guild_Donate_Cost;
    public double[][] Guild_Donate_Reward;
    public int Guild_Donate_Daily;
    // 길드 보스 : 몬스터 Id, 단계별 체력(길드원 주간 누적 피해), 단계별 보상, 하루 도전 횟수, 도전 시간(초), 보스 공격력(메인 캐릭터 최대 체력 비율)
    public int Guild_Boss_Monster;
    public double[] Guild_Boss_Hp;
    public RewardData[] Guild_Boss_Reward;
    public int Guild_Boss_Daily;
    public float Guild_Boss_Time;
    public double Guild_Boss_Attack_Per;
    // 공성전 : 하루 공격 횟수, 제한 시간, 성문 체력 = 수비 길드원 체력 합 x Gate_Hp_Per, 승리 시 길드 점수(goods3), 보상 [승리, 패배]
    public int Guild_Siege_Daily;
    public float Guild_Siege_Time;
    public double Guild_Siege_Gate_Hp_Per;
    public int Guild_Siege_Point;
    public RewardData[] Guild_Siege_Reward;
    // PVP : 하루 도전 횟수, 하루 무료 새로고침 횟수·이후 비용, 시작 점수, 입장 때 주는 패배 보상, 승리 추가 보상,
    // 승리 점수 [기본, (상대 점수 - 내 점수) 배율, 최소, 최대], 후보가 모자랄 때 봇 = 내 스냅샷 x [강함, 비슷함, 약함]
    public int Pvp_Daily;
    public int Pvp_Refresh_Free;
    public RewardData Pvp_Refresh_Cost;
    public int Pvp_Start_Score;
    public RewardData[] Pvp_Lose_Reward;
    public RewardData[] Pvp_Win_Reward;
    public double[] Pvp_Win_Score;
    public double[] Pvp_Bot_Rate;
    // PVP 체력 보정 : [목표 체력/공격 비, 최소 배율, 최대 배율]
    public double[] Pvp_Hp_Scale;
    // 디펜스 레이드 : 몬스터가 나오는 시간(초), 수호석 체력 = 나올 몬스터 전부의 공격력 합 x Stone_Hp_Per
    public float Raid_Spawn_Time;
    public double Raid_Stone_Hp_Per;
    // 대장간 : 제작 1회 비용, n회 제작 횟수, 분해 보상 (등급 순)
    public RewardData Craft_Cost;
    public int Craft_Multi;
    public RewardData[] Craft_Dismantle_Reward;

    public SystemData()
    {
        JsonData jsonData = ChartManager.Instance.GetChartJsonData("SystemChart");
        for (int i = 0; i < jsonData.Count; i++)
        {
            string id = GameUtils.GameUtils.TryParse<string>("System_Id", jsonData[i]);
            string value = GameUtils.GameUtils.TryParse<string>("System_Values", jsonData[i]);
            switch (id)
            {
                case "Guild_Create_Cost": Guild_Create_Cost = ParsePairs(value)[0]; break;
                case "Guild_Max_Member": Guild_Max_Member = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Level_Exp": Guild_Level_Exp = ParseArray<double>(value); break;
                case "Guild_Attend_Reward": Guild_Attend_Reward = ParseArray<double>(value); break;
                case "Guild_Donate_Cost": Guild_Donate_Cost = ParsePairs(value); break;
                case "Guild_Donate_Reward": { double[] v = ParseArray<double>(value); Guild_Donate_Reward = new[] { new[] { v[0], v[1] }, new[] { v[2], v[3] } }; break; }
                case "Guild_Donate_Daily": Guild_Donate_Daily = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Boss_Monster": Guild_Boss_Monster = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Boss_Hp": Guild_Boss_Hp = ParseArray<double>(value); break;
                case "Guild_Boss_Reward": Guild_Boss_Reward = ParsePairs(value); break;
                case "Guild_Boss_Daily": Guild_Boss_Daily = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Boss_Time": Guild_Boss_Time = GameUtils.GameUtils.TryParse<float>(value); break;
                case "Guild_Boss_Attack_Per": Guild_Boss_Attack_Per = GameUtils.GameUtils.TryParse<double>(value); break;
                case "Guild_Siege_Daily": Guild_Siege_Daily = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Siege_Time": Guild_Siege_Time = GameUtils.GameUtils.TryParse<float>(value); break;
                case "Guild_Siege_Gate_Hp_Per": Guild_Siege_Gate_Hp_Per = GameUtils.GameUtils.TryParse<double>(value); break;
                case "Guild_Siege_Point": Guild_Siege_Point = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Guild_Siege_Reward": Guild_Siege_Reward = ParsePairs(value); break;
                case "Pvp_Daily": Pvp_Daily = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Pvp_Refresh_Free": Pvp_Refresh_Free = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Pvp_Refresh_Cost": Pvp_Refresh_Cost = ParsePairs(value)[0]; break;
                case "Pvp_Start_Score": Pvp_Start_Score = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Pvp_Lose_Reward": Pvp_Lose_Reward = ParsePairs(value); break;
                case "Pvp_Win_Reward": Pvp_Win_Reward = ParsePairs(value); break;
                case "Pvp_Win_Score": Pvp_Win_Score = ParseArray<double>(value); break;
                case "Pvp_Bot_Rate": Pvp_Bot_Rate = ParseArray<double>(value); break;
                case "Pvp_Hp_Scale": Pvp_Hp_Scale = ParseArray<double>(value); break;
                case "Raid_Spawn_Time": Raid_Spawn_Time = GameUtils.GameUtils.TryParse<float>(value); break;
                case "Raid_Stone_Hp_Per": Raid_Stone_Hp_Per = GameUtils.GameUtils.TryParse<double>(value); break;
                case "Craft_Cost": Craft_Cost = ParsePairs(value)[0]; break;
                case "Craft_Multi": Craft_Multi = GameUtils.GameUtils.TryParse<int>(value); break;
                case "Craft_Dismantle_Reward": Craft_Dismantle_Reward = ParsePairs(value); break;
            }
            // 기존 키 이름 그대로
            foreach (PassType type in Enum.GetValues(typeof(PassType)))
            {
                if (id == $"Pass_Price_{type}")
                    Pass_Price[type] = GameUtils.GameUtils.TryParse<double>(value);
            }
            foreach (SummonType type in Enum.GetValues(typeof(SummonType)))
            {
                if (id == $"Summon_{type}_Number")
                    Summon_Number[type] = ParseArray<int>(value);
                else if (id == $"Summon_{type}_Cost")
                    Summon_Cost[type] = ParseArray<double>(value);
                else if (id == $"SummonTicket_{type}")
                    Summon_Ticket[type] = GameUtils.GameUtils.TryParse<int>(value);
            }
        }
    }

    static T[] ParseArray<T>(string _value) => Array.ConvertAll(_value.Split(','), x => GameUtils.GameUtils.TryParse<T>(x.Trim()));

    // "재화 Id, 수, 재화 Id, 수 ..."
    static RewardData[] ParsePairs(string _value)
    {
        double[] v = ParseArray<double>(_value);
        RewardData[] pairs = new RewardData[v.Length / 2];
        for (int i = 0; i < pairs.Length; i++)
            pairs[i] = new RewardData((int)v[i * 2], v[i * 2 + 1]);
        return pairs;
    }

    // _idx 버튼의 소환 횟수 (마지막 버튼은 배수)
    public int GetSummonCount(SummonType _summonType, int _idx, int _multiple)
    {
        int[] numbers = Summon_Number[_summonType];
        return numbers[_idx] * (_idx == numbers.Length - 1 ? _multiple : 1);
    }

    // 소환권이 횟수만큼 있으면 소환권, 아니면 다이아 (유물은 소환권 없음)
    public RewardData GetSummonCost(SummonType _summonType, int _idx, int _multiple)
    {
        int count = GetSummonCount(_summonType, _idx, _multiple);
        if (Summon_Ticket.TryGetValue(_summonType, out int ticketId) && ItemManager.Instance.GetItemCount(ticketId) >= count)
            return new RewardData(ticketId, count);
        return new RewardData((int)DataId.Jewel, Summon_Cost[_summonType][_idx] * count / Summon_Number[_summonType][_idx]);
    }
}
