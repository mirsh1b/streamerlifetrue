using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        // An explicit setting of the *game within the game*, not the player's Unity graphics menu.
        // Installed PC ownership, safe host render demand, and current allocation are separate facts.
        private static System.Collections.Generic.IReadOnlyList<int> GameQualityOptions=>CareerProfile.GameQualityOptions;
        private static string GameQualityCaption(int height)=>height==0?"Авто":height+"p";
        private void OpenGameGraphics()
        {
            if(career==null||captured)return;
            var panel=BeginShellPopup("Настройки графики Контура",223,112,706,424);
            if(panel==null)return;
            ui.Fill(panel,"Акцент Контура",0,9,4,38,DeskPalette.Hex(0xa8cc9d));
            ui.Label(panel,"Графика Контура",22,8,493,45,"КОНТУР   /   ИЗОБРАЖЕНИЕ",24,true);
            ui.Button(panel,"Закрыть графику Контура",548,15,133,34,"Закрыть",()=>DismissApplications());
            var installed=ui.Label(panel,"Установленный ПК",22,61,659,57,"",17,true);
            ui.Fill(panel,"Разделитель качества",22,124,659,1,DeskPalette.Rim);
            ui.Label(panel,"Качество внутренней игры",22,132,659,28,"Верхний предел выбранного разрешения",15,false,DeskPalette.Soft);
            var options=new Button[GameQualityOptions.Count];
            var setting=ui.Label(panel,"Выбранный лимит",22,278,659,49,"",16,true);
            var current=ui.Label(panel,"Реальная игровая текстура",22,327,659,31,"",14,false,DeskPalette.Soft);
            ui.Label(panel,"Ограничение хоста",22,360,659,37,
                "Экран и доступная память могут снизить размер. Кадры/с — лимит виртуального источника, не замер FPS вашего компьютера.",
                13,false,DeskPalette.Soft);
            var error=ui.Label(panel,"Ошибка графики",22,398,659,23,"",12,true,DeskPalette.Salmon);
            for(int i=0;i<GameQualityOptions.Count;i++)
            {
                int h=GameQualityOptions[i];
                options[i]=ui.Button(panel,"Качество КОНТУРА "+h,22+i%3*222,169+i/3*52,215,45,GameQualityCaption(h),()=>{
                    if(!career.SetGameQualityHeight(h)){DeskWidgets.Set(error,career.LastError??"Режим недоступен.");return;}
                    DeskWidgets.Set(error,"");Cue("click");
                    if(ArenaFrameRequested)RefreshArena();
                    RefreshQuality();
                });
            }
            RefreshQuality();
            Cue("click");

            void RefreshQuality()
            {
                var profile=career.Profile;string id=profile.EquippedEquipmentId(EquipmentCategory.PC);
                var pc=EquipmentCatalog.Get(id)??EquipmentCatalog.Get(EquipmentCatalog.StarterPc);
                int chosen=profile.GameQualityHeight;
                DeskWidgets.Set(installed,"Установлено: "+pc.Name+"\nЛимит ПК: "+pc.GameRenderWidth+" × "+pc.GameRenderHeight+"   /   до "+pc.GameFramesPerSecond+" к/с");
                for(int i=0;i<options.Length;i++)
                {
                    int h=GameQualityOptions[i];bool available=profile.CanSelectGameQualityHeight(h);
                    options[i].interactable=available;
                    var colors=options[i].colors;
                    colors.normalColor=h==chosen?DeskPalette.Hex(0x405845):DeskPalette.Deep;
                    options[i].colors=colors;
                    DeskWidgets.Set(options[i].GetComponentInChildren<Text>(),GameQualityCaption(h)+(h==chosen?" · выбрано":!available?" · нужна техника":""));
                }
                var planned=ContourViewRecipe.SurfaceBudget(id,Screen.width,Screen.height,true,IsDirectMonitor,SystemInfo.graphicsMemorySize,chosen);
                DeskWidgets.Set(setting,"Выбрано: "+GameQualityCaption(chosen)+"\nВ игровом режиме на текущем экране: до "+planned.Width+" × "+planned.Height);
                var texture=arenaStage?.Surface;
                DeskWidgets.Set(current,texture!=null?
                    "Выделенная текстура: "+texture.width+" × "+texture.height+"   /   до "+arenaStage.FrameCap+" к/с":
                    "Игровой источник ещё не выделен.");
            }
        }
    }
}
