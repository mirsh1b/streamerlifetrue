using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Display samples are source material medians in sRGB, not promises about lighting in the room.
    public sealed partial class ComputerDesktop
    {
        private static readonly string[] Surfaces={"Стены","Столешница","Пол","Потолок","Шторы"};
        private static readonly int[][] FinishSwatches={
            new[]{0x879887,0xd8d1c1,0x9a998f,0x7e987d,0x657076,0x3b3b3a},
            new[]{0xac947d,0x79563e,0xb98c53,0x898783,0x839481,0x363a3b},
            new[]{0x816043,0xcec0a4,0xb78242,0x847b6b,0x684932,0x3f4140},
            new[]{0xeeeae0,0xf6f6f1,0xe9dab9,0xc4c9ca,0xa6bac7,0x515456},
            new[]{0xa6a694,0xe4dfd4,0x9ca3a0,0x425364,0x575a5d,0x343638}
        };
        private readonly int[] draftPaint=new int[5];
        private int surfaceTab;
        private int CurrentPaint(int surface)
        {
            var p=career.Profile;
            return surface==0?p.WallPaintIndex:surface==1?p.DeskFinishIndex:surface==2?p.FloorFinishIndex:surface==3?p.CeilingPaintIndex:p.CurtainFinishIndex;
        }
        private static string PaintName(int surface,int index)=>surface==0?InteriorRules.WallPaintName(index):surface==1?
            InteriorRules.DeskFinishName(index):surface==2?InteriorRules.FloorFinishName(index):surface==3?InteriorRules.CeilingPaintName(index):InteriorRules.CurtainFinishName(index);
        private void OpenInterior()
        {
            if(career.ActiveSession!=null){Hint("Отделку можно поменять между эфирами.");return;}
            for(int i=0;i<draftPaint.Length;i++)draftPaint[i]=CurrentPaint(i);surfaceTab=0;Show(Page.Interior);
        }
        private void BuildInterior()
        {
            Section(body,"МАСТЕРСКАЯ  /  БЕЗ ОПЛАТЫ",9,0,1085);Title(body,"Отделка квартиры",9,25,1090);
            var menu=DeskWidgets.Box(body,"Поверхности",0,91,254,307);ui.Fill(menu,"Фон",0,0,254,307,DeskPalette.Base);
            Section(menu,"ПОВЕРХНОСТЬ",11,8,232);
            bool changed=false;
            for(int i=0;i<Surfaces.Length;i++){
                int surface=i;float y=43+51*i;bool selected=i==surfaceTab;
                var b=ui.Button(menu,"Категория "+Surfaces[i],10,y,234,47,"",()=>{
                    if(surfaceTab!=surface){surfaceTab=surface;Cue("click");Show(Page.Interior);SelectPaintButton("Категория "+Surfaces[surface]);}
                });
                PaintChip(b.transform,9,9,29,29,i,draftPaint[i]);
                ui.Label(b.transform,"Категория",49,0,174,47,Surfaces[i],17,true);
                if(selected)ui.Fill(b.transform,"Текущая категория",0,0,3,47,DeskPalette.Iris);
                changed|=draftPaint[i]!=CurrentPaint(i);
            }
            var panel=DeskWidgets.Box(body,"Образцы",268,91,844,307);ui.Fill(panel,"Фон",0,0,844,307,DeskPalette.Panel);
            Section(panel,"ОБРАЗЦЫ  /  "+Surfaces[surfaceTab].ToUpperInvariant(),13,9,808);
            for(int i=0;i<InteriorRules.FinishCount;i++){
                int id=i,area=surfaceTab;float x=12+(i%3)*276,y=52+(i/3)*117;
                string buttonId=Surfaces[area]+" "+id;
                var b=ui.Button(panel,buttonId,x,y,267,107,"",()=>{
                    draftPaint[area]=id;Cue("click");Show(Page.Interior);SelectPaintButton(buttonId);
                });
                PaintChip(b.transform,10,15,51,75,area,i);
                ui.Label(b.transform,"Материал",71,4,187,59,PaintName(area,id),17,true);
                bool selected=draftPaint[area]==id,applied=CurrentPaint(area)==id;
                string state=applied?"Сейчас в квартире":selected?"Выбрано":"Образец";
                ui.Label(b.transform,"Состояние",72,68,181,31,state,13,false,selected?DeskPalette.Iris:DeskPalette.Soft);
                if(selected)ui.Fill(b.transform,"Выбор",0,0,3,107,DeskPalette.Iris);
            }
            ui.Label(body,"Статус выбора",8,409,596,82,changed
                ?"Выбор ещё не применён. Можно настроить другие поверхности или выйти без сохранения."
                :"В квартире выставлены эти материалы. Оттенки меняются в зависимости от освещения.",17,false,DeskPalette.Soft);
            var apply=ui.Button(body,"Применить отделку",620,423,200,58,"Применить",()=>ApplyInterior(false),true);
            apply.interactable=changed;
            var inspect=ui.Button(body,"Осмотреть квартиру",832,423,280,58,changed?"Применить и встать":"Встать и осмотреть",()=>ApplyInterior(true));
            preferredFocus=changed?(Selectable)apply:inspect;
            footerDefault="Все пять материалов сохраняются вместе. Окраска ткани не открывает шторы.";
        }
        private void PaintChip(Transform parent,float x,float y,float w,float h,int surface,int id)
        {
            ui.Fill(parent,"Рамка образца",x,y,w,h,DeskPalette.Soft);
            ui.Fill(parent,"Образец",x+2,y+2,w-4,h-4,DeskPalette.Hex(FinishSwatches[surface][id]));
            if(surface==0&&id==0)ui.Fill(parent,"Боковые стены",x+w*.5f,y+2,w*.5f-2,h-4,DeskPalette.Hex(0xd8d2c3));
        }
        private void SelectPaintButton(string id)
        {
            var es=UnityEngine.EventSystems.EventSystem.current;if(es==null||suspended)return;
            foreach(var s in ui.FocusOrder)if(s!=null&&s.name==id){es.SetSelectedGameObject(s.gameObject);return;}
        }
        private void ApplyInterior(bool inspect)
        {
            if(career.ActiveSession!=null){Fail();return;}
            bool changed=false;for(int i=0;i<draftPaint.Length;i++)changed|=draftPaint[i]!=CurrentPaint(i);
            if(changed&&!career.SetInteriorPaint(draftPaint[0],draftPaint[1],draftPaint[2],draftPaint[3],draftPaint[4])){Fail();return;}
            Cue("click");
            if(inspect){Show(Page.Studio);StandRequested?.Invoke();return;}
            Show(Page.Interior);Hint("Отделка всех поверхностей сохранена.");
        }
    }
}
