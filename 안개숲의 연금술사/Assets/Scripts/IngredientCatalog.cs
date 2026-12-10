using System;

// 조합, 상점과 안내창에서 같은 재료 이름과 분류를 사용한다.
public static class IngredientCatalog
{
    public const int Count = 9;
    public const string Mushroom = "시듦버섯";
    public const string Powder = "졸음나방 날개가루";
    public const string Slime = "허물달팽이 진액";
    public const string Thorn = "썩은별 가시";
    public const string Scale = "불씨도롱뇽 비늘";

    public static readonly string[] LegacyBaseIngredients =
    {
        "홍등열매", "갑각잎", "새살꽃", Mushroom, "바람씨앗"
    };

    public static readonly string[] Additives = { Powder, Slime, Thorn, Scale };

    // 앞의 여섯 칸은 기존 상점 저장 파일과 같은 순서다.
    public static readonly string[] AllIngredients =
    {
        "홍등열매", "갑각잎", "새살꽃", Mushroom, "바람씨앗",
        Powder, Slime, Thorn, Scale
    };

    // 예전 분류 이름은 호출 호환용으로만 유지한다. 현재는 9종 모두 재료다.
    public static readonly string[] BaseIngredients=AllIngredients;
    public static readonly string[] CoreIngredients={"홍등열매","갑각잎","새살꽃","바람씨앗"};
    public static readonly string[] SpecialIngredients={Mushroom,Powder,Slime,Thorn,Scale};
    public static bool IsIngredient(string name)=>Array.IndexOf(AllIngredients,Normalize(name))>=0;
    public static bool IsFormerAdditive(string name)=>Array.IndexOf(Additives,Normalize(name))>=0;
    public static string Normalize(string name)
    {
        if (name == null) return null;
        switch (name.Trim())
        {
            case "졸음가루":
            case "수면가루": return Powder;
            case "달팽이 진액": return Slime;
            case "불씨 비늘": return Scale;
            default: return name.Trim();
        }
    }

    public static bool IsBase(string name)
    {
        return IsIngredient(name);
    }

    public static bool IsAdditive(string name)
    {
        return false;
    }

    public static string DisplayName(string name)
    {
        name = Normalize(name);
        return name == Powder ? "졸음가루" : name;
    }

    public static string Description(string name)
    {
        int index=Array.IndexOf(AllIngredients,Normalize(name));
        return index<0?"재료 2개를 조합해 물약을 제조합니다.":ReviewedGameText.Get("MAT-"+(index+1).ToString("00"));
    }
    public static string AdditiveDescription(string name)=>Description(name);
}
