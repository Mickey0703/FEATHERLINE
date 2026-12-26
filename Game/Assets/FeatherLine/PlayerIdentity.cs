using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    const int MaxLetters=10;
    static bool ValidName(string value){
        if(string.IsNullOrEmpty(value)||value.Length>MaxLetters)return false;
        foreach(char c in value)if(c<'A'||c>'Z')return false;
        return true;
    }
    static readonly Color32[] KitColors={
        new Color32(60,119,235,255),new Color32(225,48,79,255),
        new Color32(36,210,151,255),new Color32(177,94,240,255)
    };
    PlayerCard displayCard;
    PlayerCard Look=>campusPlay||touring||page==Page.Campus||page==Page.Tour?activeCard:displayCard??activeCard;
    string PlayerTag=>Look.tag;
    int editingName=-1;
    string pendingName="";
    bool replaceName;
    string LookKey(int id)=>pref+"identity."+activeSlot+"."+id;
    string NameChoice(int id){
        string name=PlayerPrefs.GetString(LookKey(id),"");
        return ValidName(name)?name:"";
    }
    int KitChoice(int id)=>Mathf.Clamp(PlayerPrefs.GetInt(LookKey(id),0),0,KitColors.Length);
    PlayerCard PlayerLook(bool online,bool host){
        var p=JsonUtility.FromJson<PlayerCard>(JsonUtility.ToJson(activeCard));
        int id=online?26:24;
        string name=NameChoice(id);
        int kit=KitChoice(id+1);
        bool fresh=online && !PlayerPrefs.HasKey(Key(activeSlot)) && !probeRoom;
        if(name!="")p.tag=name;
        else if(fresh)p.tag=host?"HOST":"GUEST";
        if(kit!=0)p.kit=kit-1;
        else if(fresh)p.kit=host?0:1;
        return p;
    }
    void DressForPlay(){
        displayCard=campusPlay||touring?activeCard:PlayerLook(link!=null,link==null||link.Host);
        human.Dress(displayCard,touring?nearId:0);
        if(link==null && opponent!=null){
            int id=touring?farId:campusPlay?fixtureRival:1;
            int kit=id%4;
            if(kit==displayCard.kit)kit=(kit+1)%4;
            opponent.Dress(new PlayerCard{tag=FriendTag,kit=kit,bat=id%3,build=1+id%2},touring?farId:0);
        }
    }
    void BeginName(int id){
        editingName=id;pendingName=NameChoice(id);replaceName=true;
    }
    void ReadName(string input){
        foreach(char c in input){
            if(c=='\b'){
                replaceName=false;
                if(pendingName.Length>0)pendingName=pendingName.Substring(0,pendingName.Length-1);
            }
            if((c>='a' && c<='z')||(c>='A' && c<='Z')){
                if(replaceName)pendingName="";
                replaceName=false;
                if(pendingName.Length<MaxLetters)pendingName+=char.ToUpperInvariant(c);
            }
        }
    }
    void ConfirmName(){
        if(ValidName(pendingName))PlayerPrefs.SetString(LookKey(editingName),pendingName);
        else PlayerPrefs.DeleteKey(LookKey(editingName));
        PlayerPrefs.Save();editingName=-1;
        DressForPlay();
    }
    void EditNameInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){editingName=-1;return;}
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetMouseButtonDown(0)){
            ConfirmName();return;
        }
        if(Input.GetKeyDown(KeyCode.Delete)){pendingName="";replaceName=false;}
        bool paste=(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||
            Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand)) && Input.GetKeyDown(KeyCode.V);
        ReadName(paste?GUIUtility.systemCopyBuffer:Input.inputString);
    }
 }
}
