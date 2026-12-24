using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class ApartmentGameFlow
    {
        SceneConsolePanel hoverConsole;int hoveredKey=-1;double hoverAgain;
        bool CanInspectConsole=>inspecting&&focused&&!IsPaused&&Mode==ApartmentMode.Computer&&
            !enteringMonitor&&ComputerView==ComputerViewMode.Physical&&!desktop.WantsPointerLock&&!desktop.HasSystemPopup&&
            rig.SceneConsole!=null&&rig.SceneConsole.Mounted;
        void ReadDeskSceneSwitch(ref string hint)
        {
            if(!CanInspectConsole){hoverConsole=null;hoveredKey=-1;return;}
            var panel=rig.SceneConsole;bool click=Input.GetMouseButtonDown(0);
            // Desktop's world canvases are already suspended during free look; ordinary cursor clicks remain theirs.
            if(click||panel!=hoverConsole||Time.unscaledTimeAsDouble>=hoverAgain)
            {
                var eye=Player.Eyes.transform;
                hoveredKey=panel.Aim(new Ray(eye.position,eye.forward));hoverAgain=Time.unscaledTimeAsDouble+.07;hoverConsole=panel;
            }
            hint=SceneConsolePanel.Hint(hoveredKey);
            if(!click||hoveredKey<0)return;
            panel.Press(hoveredKey);
            if(Career.SetSceneFromController(SceneConsolePanel.Scene(hoveredKey)))
            {
                panel.SetScene(Career.Profile.SceneSelection);Notify("Сцена: "+SceneConsolePanel.Name(hoveredKey));
            }
            else Notify(string.IsNullOrEmpty(Career.LastError)?"Не удалось сменить сцену.":Career.LastError);
        }
    }
}
