using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private int previewFinish;
        private static readonly string[] FinishNames={"Заводская","Лагуна","Янтарь","Ультрафиолет"};
        private static readonly int[] FinishMilestones={0,3,7,15};
        private static readonly int[] FinishColors={0xffffff,0xaffadd,0xffbb99,0xc1acff};

        private void BuildFinishes()
        {
            Section(body,"КОНТУР  /  ЭКИПИРОВКА",10,0,800);
            Title(body,"Расцветки инструмента",10,25,1090);
            bool available=ReadyStage();previewFinish=Mathf.Clamp(previewFinish,0,3);
            int unlocked=ArenaRules.UnlockedFinish(career.ArenaWins);
            var shot=ui.Fill(body,"Витрина",0,91,626,350,DeskPalette.Base);
            if(available){
                var raw=DeskWidgets.Box(shot.transform,"Настоящая 3D-модель",0,0,624,351).gameObject.AddComponent<RawImage>();
                raw.texture=arenaStage.Surface;raw.raycastTarget=false;arenaStage.ShowFinish(previewFinish);
            }
            ui.Label(body,"Название",12,446,601,50,FinishNames[previewFinish],23,true);
            var panel=DeskWidgets.Box(body,"Доступные расцветки",644,91,468,406);
            ui.Fill(panel,"Фон",0,0,468,406,DeskPalette.Panel);
            for(int i=0;i<FinishNames.Length;i++){
                int id=i;float y=10+i*58;
                var b=ui.Button(panel,"Осмотреть "+id,12,y,442,49,"",()=>{
                    if(previewFinish==id)return;previewFinish=id;Cue("click");Show(Page.Finishes);
                });
                ui.Fill(b.transform,"Образец",11,12,25,25,DeskPalette.Hex(FinishColors[id]));
                ui.Label(b.transform,"Цвет",48,0,244,49,FinishNames[id],17,true);
                string badge=career.ArenaFinish==i?"Надето":i<=unlocked?"Открыто":FinishMilestones[i]+" побед";
                ui.Label(b.transform,"Доступ",277,0,150,49,badge,15,false,DeskPalette.Soft,TextAnchor.MiddleRight);
                if(previewFinish==i)ui.Fill(b.transform,"Выбор",0,0,3,49,DeskPalette.Iris);
            }
            bool can=previewFinish<=unlocked&&career.ArenaFinish!=previewFinish;
            string state=previewFinish>unlocked?"Требуется побед: "+FinishMilestones[previewFinish]+". Сейчас: "+career.ArenaWins
                :career.ArenaFinish==previewFinish?"Эта расцветка уже надета.":"Открыто. Можно надеть бесплатно.";
            ui.Label(panel,"Условие",12,251,443,77,state,17,false,DeskPalette.Soft);
            var equip=ui.Button(panel,"Надеть расцветку",12,339,443,53,can?"Надеть расцветку":"Расцветка инструмента",()=>{
                if(!career.EquipArenaFinish(previewFinish)){Fail();return;}
                Cue("upgrade");Show(Page.Finishes);Hint("Надето: "+FinishNames[previewFinish]);
            },can);equip.interactable=can;preferredFocus=can?(Selectable)equip:back;
            footerDefault="Расцветки дают за победы. Они не влияют на точность, не требуют оплаты и не выпадают случайно.";
        }
    }
}
