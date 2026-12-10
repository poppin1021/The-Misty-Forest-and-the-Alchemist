using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

[CreateAssetMenu(menuName="안개숲/키워드 설명 사전")]
public class KeywordGlossary:ScriptableObject
{
    [Serializable]public class Entry
    {
        public string id,title;
        public string[] aliases;
        [TextArea(2,5)]public string description;
        public Entry(string key,string name,string text,params string[] words){id=key;title=name;description=text;aliases=words;}
    }
    public Entry[] entries;
    public List<Entry> Find(string text)
    {
        text=Regex.Replace(text??"","<[^>]*>","");var found=new List<Entry>();var used=new HashSet<string>();
        foreach(var entry in entries??Array.Empty<Entry>()){
            if(entry==null||string.IsNullOrEmpty(entry.id)||string.IsNullOrEmpty(entry.description))continue;
            bool matches=!string.IsNullOrEmpty(entry.title)&&text.Contains(entry.title);
            foreach(var alias in entry.aliases??Array.Empty<string>())if(!string.IsNullOrWhiteSpace(alias)&&text.Contains(alias))matches=true;
            if(matches&&used.Add(entry.id))found.Add(entry);
        }
        return found;
    }
    public Entry AtRichTextIndex(string text,int richIndex)
    {
        if(string.IsNullOrEmpty(text)||richIndex<0)return null;
        var plain=new System.Text.StringBuilder();var map=new List<int>();bool tag=false;
        for(int i=0;i<text.Length;i++){if(text[i]=='<'){tag=true;continue;}if(tag){if(text[i]=='>')tag=false;continue;}plain.Append(text[i]);map.Add(i);}
        int position=map.BinarySearch(richIndex);if(position<0)return null;
        string value=plain.ToString();Entry best=null;int longest=0;
        foreach(var entry in entries??Array.Empty<Entry>())
        {
            if(entry==null)continue;var words=new List<string>{entry.title};words.AddRange(entry.aliases??Array.Empty<string>());
            foreach(var word in words){if(string.IsNullOrEmpty(word)||word.Length<=longest)continue;int start=0;
                while((start=value.IndexOf(word,start,StringComparison.Ordinal))>=0){if(position>=start&&position<start+word.Length){best=entry;longest=word.Length;break;}start+=word.Length;}}
        }
        return best;
    }
    public string Highlight(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var words = new HashSet<string>();
        foreach (var entry in entries ?? Array.Empty<Entry>())
        {
            if (entry == null || string.IsNullOrEmpty(entry.description)) continue;
            if (!string.IsNullOrWhiteSpace(entry.title)) words.Add(entry.title);
            foreach (var alias in entry.aliases ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(alias)) words.Add(alias);
        }
        var ordered = new List<string>(words);
        ordered.Sort((a,b) => b.Length.CompareTo(a.Length));
        if (ordered.Count == 0) return text;
        string pattern = string.Join("|", ordered.ConvertAll(Regex.Escape));
        // Never match inside TMP tags, including existing color or sprite attributes.
        return Regex.Replace(text, "<[^>]*>|" + pattern, match =>
            match.Value.StartsWith("<") ? match.Value : "<color=#FFD166>" + match.Value + "</color>");
    }
    public static Entry[] Defaults()=>new[]{
        new Entry("draw","추출","가방에서 재료를 꺼내 손에 추가합니다."),
        new Entry("armor","방어도","기본 피해와 화상 피해를 먼저 막습니다. 다음 자기 턴 시작에 사라집니다. 관통·중독·출혈 피해는 막지 못합니다."),
        new Entry("pierce","관통","방어도를 무시하고 체력에 피해를 줍니다.","방어도 무시 피해"),
        new Entry("weak","약화","남은 턴 동안 주는 기본 피해와 관통 피해가 25% 감소합니다. 다시 부여하면 기간이 추가됩니다."),
        new Entry("vulnerable","취약","남은 턴 동안 받는 기본 피해와 관통 피해가 25% 증가합니다. 다시 부여하면 기간이 추가됩니다."),
        new Entry("poison_burst","중독 폭발","남은 중독의 총 피해를 즉시 증폭해 주고 중독을 없앱니다. 중독이 없는 적에게는 일반 중독을 부여합니다."),
        new Entry("poison","중독","적 턴 종료 시 기본 피해 2를 받습니다. 수치는 남은 턴 수이며, 다시 부여하면 기간이 추가됩니다. 차로 턴당 피해를 올릴 수 있습니다."),
        new Entry("burn","화상","내 턴 종료에 표시된 수치만큼 피해를 받고 수치가 1 감소합니다. 방어도로 막을 수 있으며, 다시 부여하면 수치가 더해집니다."),
        new Entry("bleed","출혈","내 턴 종료에 표시된 수치만큼 피해를 받고 수치가 1 감소합니다. 방어도를 무시하며, 다시 부여하면 수치가 더해집니다."),
        new Entry("corruption","오염","표시된 개수의 손패 재료를 사용할 수 없습니다. 보라색으로 표시되며 돌진이 끝나면 해제됩니다.","재료 오염"),
        new Entry("strength","힘","모든 공격의 피해가 표시된 수치만큼 증가합니다."),
        new Entry("next_attack","다음 공격 강화","다음 공격 행동 한 번의 각 타격에 피해가 표시된 수치만큼 증가합니다.","다음 공격 피해","다음 공격 1회"),
        new Entry("afterheat","잔열","다음 물약 한 개의 효과가 강화됩니다."),
        new Entry("repeat","잔향","예약된 물약 효과가 다음 내 턴에 한 번 더 발동합니다.","재발동","다음 내 턴:")
    };
}
