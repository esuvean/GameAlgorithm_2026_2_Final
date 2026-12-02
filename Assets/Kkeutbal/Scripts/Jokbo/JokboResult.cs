using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>족보 종류. 숫자가 클수록 강한 족보입니다. (교수님 6강 HandRank 역할)</summary>
    public enum JokboType
    {
        Kkeut = 0,      // 족보 없음
        Jjak,           // 같은 달 2장
        DuJjak,         // 같은 달 2장 × 2쌍
        Ppeok,          // 같은 달 3장
        Modum,          // 같은 종류 5장
        Dan,            // 홍단·청단·초단
        Godori,         // 2·4·8월 열끗
        Samgwang,       // 광 3장
        Yeondal,        // 이어지는 달 5장
        Sagwang,        // 광 4장
        Chongtong,      // 같은 달 4장
        Ogwang          // 광 5장
    }

    /// <summary>족보 이름, 조건, 기본 끗·배 표. (교수님 6강 GetBaseScore 역할)</summary>
    public static class JokboInfo
    {
        public static readonly JokboType[] StrongestFirst =
        {
            JokboType.Ogwang, JokboType.Chongtong, JokboType.Sagwang, JokboType.Yeondal, JokboType.Samgwang,
            JokboType.Godori, JokboType.Dan, JokboType.Modum, JokboType.Ppeok, JokboType.DuJjak,
            JokboType.Jjak, JokboType.Kkeut
        };

        public static string Name(JokboType type)
        {
            switch (type)
            {
                case JokboType.Ogwang: return "오광";
                case JokboType.Chongtong: return "총통";
                case JokboType.Sagwang: return "사광";
                case JokboType.Yeondal: return "연달";
                case JokboType.Samgwang: return "삼광";
                case JokboType.Godori: return "고도리";
                case JokboType.Dan: return "단";
                case JokboType.Modum: return "모둠";
                case JokboType.Ppeok: return "뻑";
                case JokboType.DuJjak: return "두짝";
                case JokboType.Jjak: return "짝";
                default: return "끗";
            }
        }

        public static string Condition(JokboType type)
        {
            switch (type)
            {
                case JokboType.Ogwang: return "광 5장";
                case JokboType.Chongtong: return "같은 달 4장";
                case JokboType.Sagwang: return "광 4장";
                case JokboType.Yeondal: return "이어지는 달 5장 (예: 3·4·5·6·7월)";
                case JokboType.Samgwang: return "광 3장";
                case JokboType.Godori: return "2·4·8월 열끗 3장";
                case JokboType.Dan: return "홍단·청단·초단 중 하나의 띠 3장";
                case JokboType.Modum: return "같은 종류 5장 (열끗·띠·피)";
                case JokboType.Ppeok: return "같은 달 3장";
                case JokboType.DuJjak: return "같은 달 2장 × 두 쌍";
                case JokboType.Jjak: return "같은 달 2장";
                default: return "족보 없음";
            }
        }

        /// <summary>족보별 기본 끗과 기본 배.</summary>
        public static void GetBase(JokboType type, out int kkeut, out int bae)
        {
            switch (type)
            {
                case JokboType.Ogwang: kkeut = 100; bae = 12; break;
                case JokboType.Chongtong: kkeut = 80; bae = 8; break;
                case JokboType.Sagwang: kkeut = 70; bae = 7; break;
                case JokboType.Yeondal: kkeut = 50; bae = 5; break;
                case JokboType.Samgwang: kkeut = 45; bae = 5; break;
                case JokboType.Godori: kkeut = 40; bae = 4; break;
                case JokboType.Dan: kkeut = 35; bae = 4; break;
                case JokboType.Modum: kkeut = 30; bae = 4; break;
                case JokboType.Ppeok: kkeut = 30; bae = 3; break;
                case JokboType.DuJjak: kkeut = 20; bae = 2; break;
                case JokboType.Jjak: kkeut = 10; bae = 2; break;
                default: kkeut = 5; bae = 1; break;
            }
        }
    }

    /// <summary>족보 판정 결과. (교수님 6강 PokerHandResult 역할)</summary>
    public sealed class JokboResult
    {
        public JokboType Type;
        public int BaseKkeut;
        public int BaseBae;
        public string Detail = "";              // 예: 단 → "홍단"
        public List<HwatuCard> Cards = new List<HwatuCard>();

        public string Name => string.IsNullOrEmpty(Detail) ? JokboInfo.Name(Type) : Detail;
    }
}
