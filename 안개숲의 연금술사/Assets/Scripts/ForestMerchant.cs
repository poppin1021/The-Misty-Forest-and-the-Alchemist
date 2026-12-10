using System;
using System.Linq;
using System.Collections.Generic;

// 재고는 방문 시 한 번만 생성하고 저장한다. 화면 갱신이나 이어하기로 다시 뽑지 않는다.
public static class ForestMerchant
{
    public static void Prepare(GameSaveData data)
    {
        var r=data?.forestRun;
        if(r?.activePath?.kind!=ForestNodeKind.Merchant||r.phase!=ForestPhase.Encounter)return;
        if(r.shopStockVersion==r.activePath.id+1){UpgradeCatalystSlot(r);return;}
        var random=new Random(unchecked(r.seed ^ r.activePath.id*73856093));
        var bases=IngredientCatalog.AllIngredients.ToList();
        for(int i=bases.Count-1;i>0;i--){int j=random.Next(i+1);var v=bases[i];bases[i]=bases[j];bases[j]=v;}
        // 이전 버전에서 이미 구매한 재료와 구매 상태는 유지한다.
        var ingredients=r.offers!=null&&r.offers.Length>=3?r.offers.Take(3).ToArray():bases.Take(3).ToArray();
        if(r.bought==null||!r.bought.Any(x=>x))ingredients=bases.Take(3).ToArray();
        var relics=RelicCatalog.Offers(r);
        var offers=new string[6];Array.Copy(ingredients,offers,3);Array.Copy(relics,0,offers,3,Math.Min(2,relics.Length));offers[5]=CatalystCatalog.Offers(r,1).FirstOrDefault();
        var bought=new bool[6];if(r.bought!=null)Array.Copy(r.bought,bought,Math.Min(3,r.bought.Length));
        r.offers=offers;r.bought=bought;r.shopStockVersion=r.activePath.id+1;r.catalystShopVersion=r.activePath.id+1;
    }
    static void UpgradeCatalystSlot(ForestRunData r)
    {
        if(r.catalystShopVersion==r.activePath.id+1)return;
        if(r.offers!=null&&r.offers.Length==6&&r.bought!=null&&r.bought.Length==6&&!r.bought[5])r.offers[5]=CatalystCatalog.Offers(r,1).FirstOrDefault();
        r.catalystShopVersion=r.activePath.id+1;
    }
    public static int Price(GameSaveData data,int index)
    {
        var offers=data?.forestRun?.offers;
        if(offers==null||index<0||index>=offers.Length||string.IsNullOrEmpty(offers[index]))return int.MaxValue;
        if(CatalystCatalog.Find(offers[index])!=null)return 40;
        if(index<3)return IngredientCatalog.IsFormerAdditive(offers[index])?18:12;
        switch(offers[index]) {
            case "ember_charm":return 55; case "bark_brooch":return 50; case "dew_vial":return 60;
            case "moss_heart":return 65; case "glass_hourglass":return 68; case "camp_twig":return 42;
            case "merchant_seal":return 47;
            case "obsidian_needle":return 55; case "venom_bead":return 50; case "spore_fuse":return 60;
            case "charred_wick":return 50; case "moth_dust_pouch":return 48; case "cracked_lens":return 50;
            case "bloodroot_bandage":return 42; case "clear_mind_charm":return 42; case "purifying_bell":return 48; case "scout_compass":return 55;
            default:return 50;
        }
    }
}
