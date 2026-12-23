using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Swatches are measured medians from the real art team's source materials in sRGB.
    // The model's light/roughness/tint still determine what the player sees in the apartment.
    public sealed partial class ComputerDesktop
    {
        private static readonly int[] WallSwatches={0x879887,0xd8d1c1,0x9a998f,0x7e987d,0x657076,0x3b3b3a};
        private static readonly int[] DeskSwatches={0xac947d,0x79563e,0xb98c53,0x898783,0x839481,0x363a3b};
        private int draftWall,draftDesk;
        private void OpenInterior()
        {
            if(career.ActiveSession!=null){Hint("Отделку можно поменять между эфирами.");return;}
            draftWall=career.Profile.WallPaintIndex;draftDesk=career.Profile.DeskFinishIndex;Show(Page.Interior);
        }
        private void BuildInterior()
        {
            Section(body,"МАСТЕРСКАЯ  /  БЕЗ ОПЛАТЫ",9,0,1085);
            Title(body,"Отделка квартиры",9,25,1090);
            BuildSwatches(0,true);
            BuildSwatches(563,false);
            bool changed=draftWall!=career.Profile.WallPaintIndex||draftDesk!=career.Profile.DeskFinishIndex;
            ui.Label(body,"Статус выбора",8,409,596,82,changed
                ?"Выбранные образцы пока не применены. Выход без сохранения оставит прежнюю отделку."
                :"В квартире выставлены эти материалы. Оттенки меняются в зависимости от освещения.",17,false,DeskPalette.Soft);
            var apply=ui.Button(body,"Применить отделку",620,423,200,58,"Применить",()=>ApplyInterior(false),true);
            apply.interactable=changed;
            var inspect=ui.Button(body,"Осмотреть квартиру",832,423,280,58,changed?"Применить и встать":"Встать и осмотреть",()=>ApplyInterior(true));
            preferredFocus=changed?(Selectable)apply:inspect;
            footerDefault="Образцы — цвета материалов до освещения. Текстура стен и рисунок дерева сохраняются.";
        }
        private void BuildSwatches(float x,bool walls)
        {
            var panel=DeskWidgets.Box(body,walls?"Стены":"Столешница",x,91,549,310);
            ui.Fill(panel,"Фон",0,0,549,310,DeskPalette.Panel);
            Section(panel,walls?"СТЕНЫ":"СТОЛЕШНИЦА",14,9,518);
            int selected=walls?draftWall:draftDesk,current=walls?career.Profile.WallPaintIndex:career.Profile.DeskFinishIndex;
            for(int i=0;i<InteriorRules.FinishCount;i++){
                int id=i;float bx=12+i%2*265,by=49+i/2*83;
                var b=ui.Button(panel,(walls?"Стены ":"Стол ")+i,bx,by,258,73,"",()=>{
                    if(walls)draftWall=id;else draftDesk=id;
                    Cue("click");Show(Page.Interior);
                    SelectInteriorOption(walls,id);
                });
                ui.Fill(b.transform,"Рамка образца",9,10,46,53,DeskPalette.Soft);
                ui.Fill(b.transform,"Образец",11,12,42,49,DeskPalette.Hex(walls?WallSwatches[i]:DeskSwatches[i]));
                if(walls&&i==0)ui.Fill(b.transform,"Боковые стены",33,12,20,49,DeskPalette.Hex(0xd8d2c3));
                string name=walls?InteriorRules.WallPaintName(id):InteriorRules.DeskFinishName(id);
                ui.Label(b.transform,"Материал",64,4,187,39,name,16,true);
                string state=selected==i?(current==i?"Сейчас в квартире":"Выбрано"):current==i?"Сейчас в квартире":"Образец";
                ui.Label(b.transform,"Состояние",65,40,181,29,state,13,false,selected==i?DeskPalette.Iris:DeskPalette.Soft);
                if(selected==i)ui.Fill(b.transform,"Выбор",0,0,3,73,DeskPalette.Iris);
            }
        }
        private void SelectInteriorOption(bool walls,int index)
        {
            var es=UnityEngine.EventSystems.EventSystem.current;
            if(es==null||suspended)return;
            string id=(walls?"Стены ":"Стол ")+index;
            foreach(var s in ui.FocusOrder)if(s!=null&&s.name==id){es.SetSelectedGameObject(s.gameObject);return;}
        }
        private void ApplyInterior(bool inspect)
        {
            if(career.ActiveSession!=null){Fail();return;}
            bool changed=draftWall!=career.Profile.WallPaintIndex||draftDesk!=career.Profile.DeskFinishIndex;
            if(changed&&!career.SetInteriorPaint(draftWall,draftDesk)){Fail();return;}
            Cue("click");
            if(inspect){Show(Page.Studio);StandRequested?.Invoke();return;}
            OpenInterior();Hint("Сохранено: "+InteriorRules.WallPaintName(draftWall)+" / "+InteriorRules.DeskFinishName(draftDesk)+".");
        }
    }
}
