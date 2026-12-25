#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        internal int ProbeGameSurfaceRebuilds=>arenaStage?.ProbeSurfaceRebuilds??0;
        internal int ProbeGameCadenceLimit=>arenaStage?.FrameCap??0;
        internal bool ProbeGameDirectPrimary=>IsDirectMonitor&&!DirectSide&&ProbeCanvas!=null&&ProbeCanvas.renderMode==RenderMode.ScreenSpaceOverlay;
    }

    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator WaitGameFrame(string label)
        {
            int frame=desktop.ProbeRenderedFrames;
            for(int i=0;i<120&&desktop.ProbeRenderedFrames<=frame;i++)yield return null;
            Check(label+" has another genuine arena frame",desktop.ProbeRenderedFrames>frame&&desktop.ProbeSurface!=null&&desktop.ProbeSurface.IsCreated());
        }

        void CheckActualGameBudget(string label)
        {
            var p=service.Profile;string sku=p.EquippedEquipmentId(EquipmentCategory.PC);
            Check(label+" actual primary monitor is directly focused",desktop.ProbeGameDirectPrimary);
            var expected=ContourViewRecipe.SurfaceBudget(sku,Screen.width,Screen.height,true,desktop.ProbeGameDirectPrimary,SystemInfo.graphicsMemorySize,p.GameQualityHeight);
            var actual=desktop.ProbeSurface;
            Check(label+" actual game is captured",desktop.WantsPointerLock);
            Check(label+" real RenderTexture dimensions equal actual screen/PC/preferences budget",actual!=null&&actual.width==expected.Width&&actual.height==expected.Height);
            Check(label+" configured camera cadence equals installed PC limit",desktop.ProbeGameCadenceLimit==expected.FramesPerSecond);
            report.AppendLine("GAME QUALITY "+label+": "+sku+", actual primary direct=true, actual desktop="+Screen.width+"x"+Screen.height+", host reported VRAM="+SystemInfo.graphicsMemorySize+
                ", chosen="+p.GameQualityHeight+", texture="+actual.width+"x"+actual.height+", cadence cap="+desktop.ProbeGameCadenceLimit+
                ", successful allocations="+desktop.ProbeGameSurfaceRebuilds+"; not measured GPU performance.");
        }

        void CheckVisiblePcRows(string label)
        {
            foreach(var pc in EquipmentCatalog.Items)
            {
                if(pc.Category!=EquipmentCategory.PC)continue;
                Text title=null;
                foreach(var text in desktop.ProbeCanvas.GetComponentsInChildren<Text>())
                    if(text.name=="Название"&&text.text==pc.Name){title=text;break;}
                var price=title!=null?title.transform.parent.Find("Цена и состояние")?.GetComponent<Text>():null;
                Check(label+" actual PC row title and price have rendered glyph geometry: "+pc.Id,
                    title!=null&&title.depth>=0&&title.cachedTextGenerator.vertexCount>4&&
                    price!=null&&price.depth>=0&&price.cachedTextGenerator.vertexCount>4);
            }
        }

        IEnumerator VerifyVisibleEquipmentModel(string sku,string label)
        {
            string expected=EquipmentCatalog.Get(sku).Name;Text model=null;
            // The real click rebuilds the selected device card. Do not mistake
            // the new, unsubmitted label for a selected rendered model; wait
            // only for that exact label, never for a wrong/absent selection.
            for(int frame=0;frame<=3;frame++)
            {
                model=null;
                foreach(var text in desktop.ProbeCanvas.GetComponentsInChildren<Text>())
                    if(text.name=="Модель"){model=text;break;}
                if(model==null||model.text!=expected||model.depth>=0||frame==3)break;
                yield return null;Canvas.ForceUpdateCanvases();
            }
            Check(label,model!=null&&model.text==expected&&model.depth>=0&&model.cachedTextGenerator.vertexCount>4&&
                !ButtonNamed("Действие с устройством").IsInteractable());
        }

        IEnumerator VerifyGameGraphicsSettings(Transform anchor,Camera view)
        {
            var store=new CareerStore(Path.Combine(directory,"installed-game-quality"));
            var p=CareerProfile.New();const int gross=800000;
            int fee=StreamRules.PlatformFee(gross),remaining=gross-fee;
            p.TotalGrossDonations=gross;p.TotalPlatformFees=fee;
            p.TotalTransferFees=StreamRules.WithdrawalFee(remaining);p.TotalCashTransferred=remaining-p.TotalTransferFees;
            p.Balance=p.InitialSavingsRubles+p.TotalCashTransferred;
            Check("game graphics disposable balanced ledger only",store.Commit(p,null,CareerLoadStatus.Missing,true,out _));
            service=new CareerService(store);desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            long initial=service.Profile.Balance;
            yield return Click("Графика арены");
            Check("studio opens same isolated game graphics modal without starting a show",
                desktop.HasSystemPopup&&!service.IsBroadcastLive&&!ButtonNamed("Начать эфир").IsInteractable()&&TextContains("768 × 432"));
            yield return Click("Закрыть графику Контура");Page("Studio");
            yield return Click("Окно игры");Page("Practice");yield return Click("Графика тренировки");
            Check("starter graphics menu names real 432p/30 PC and Auto",TextContains("768 × 432")&&TextContains("до 30 к/с")&&TextContains("Выбрано: Авто"));
            foreach(int height in new[]{540,720,810,900})
                Check("starter cannot select unavailable "+height,!ButtonNamed("Качество КОНТУРА "+height).IsInteractable());
            yield return Click("Качество КОНТУРА 432");Check("actual selected value persists without debit",
                service.Profile.GameQualityHeight==432&&new CareerService(store).Profile.GameQualityHeight==432&&service.Profile.Balance==initial);
            long revision=service.Profile.Revision;yield return Click("Качество КОНТУРА 432");Check("choosing same mode does not write again",revision==service.Profile.Revision);
            yield return Click("Закрыть графику Контура");yield return Click("Начать тренировочный раунд");yield return WaitGameFrame("starter");
            CheckActualGameBudget("starter");var surface=desktop.ProbeSurface;int alloc=desktop.ProbeGameSurfaceRebuilds;
            for(int i=0;i<3;i++)yield return WaitGameFrame("starter stable");
            Check("starter keeps actual shared texture and allocation across frames",ReferenceEquals(surface,desktop.ProbeSurface)&&alloc==desktop.ProbeGameSurfaceRebuilds);
            ReadSurface("game-quality-starter.png");

            desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Лавка");yield return Click("Витрина электроники");Page("Equipment");
            foreach(float scale in new[]{1f,1.3f})
            {
                desktop.SetTextScale(scale);yield return null;yield return null;Canvas.ForceUpdateCanvases();
                string label="PC catalogue "+Mathf.RoundToInt(scale*100)+"%";
                CheckVisiblePcRows(label);
                yield return Click("Устройство pc_flagship");
                yield return VerifyVisibleEquipmentModel("pc_flagship",label+" fifth Flagship row is actually reachable");
                yield return Click("Устройство "+EquipmentCatalog.StarterPc);
                yield return VerifyVisibleEquipmentModel(EquipmentCatalog.StarterPc,label+" can return to actual equipped first PC");
            }
            desktop.SetTextScale(1);
            yield return Click("Устройство pc_performance");yield return Click("Действие с устройством");Page("EquipmentReview");
            yield return Click("Оплатить устройство");Page("Equipment");
            int price=EquipmentCatalog.Get("pc_performance").PriceRubles;
            Check("real merchant receipt does not prematurely equip PC",service.Profile.Balance==initial-price&&
                service.Profile.EquippedEquipmentId(EquipmentCategory.PC)==EquipmentCatalog.StarterPc&&service.Profile.GameQualityHeight==432);
            yield return Click("Окно игры");Page("Practice");yield return Click("Графика тренировки");
            Check("paid but uninstalled PC cannot raise graphics cap",TextContains("768 × 432")&&!ButtonNamed("Качество КОНТУРА 720").IsInteractable());
            yield return Click("Закрыть графику Контура");
            // Real domain delivery actions, not simulated ownership injection. Physical parcel
            // movement is separately tested by the actual ApartmentPlayer equipment route.
            Check("carry still retains actual starter",service.PickUpDelivery()&&!service.Profile.CanSelectGameQualityHeight(720));
            Check("actual installation unlocks purchased performance tier",service.InstallDelivery()&&service.Profile.CanSelectGameQualityHeight(720)&&service.Profile.GameQualityHeight==432);
            yield return Click("Графика тренировки");
            Check("installed PC permits 720 and advertises honest cap",ButtonNamed("Качество КОНТУРА 720").IsInteractable()&&
                !ButtonNamed("Качество КОНТУРА 810").IsInteractable()&&TextContains("1280 × 720")&&TextContains("до 60 к/с"));
            yield return Click("Качество КОНТУРА 720");
            Check("selected installed quality persists and costs nothing",new CareerService(store).Profile.GameQualityHeight==720&&service.Profile.Balance==initial-price);
            yield return Click("Закрыть графику Контура");
            int beforeWidth=surface.width,beforeHeight=surface.height,beforeRebuilds=desktop.ProbeGameSurfaceRebuilds;
            yield return Click("Начать тренировочный раунд");yield return WaitGameFrame("performance");
            CheckActualGameBudget("performance");
            Check("same RenderTexture object shared; allocation occurs only if real dimensions changed",
                ReferenceEquals(surface,desktop.ProbeSurface)&&desktop.ProbeGameSurfaceRebuilds==beforeRebuilds+
                    ((surface.width!=beforeWidth||surface.height!=beforeHeight)?1:0));
            alloc=desktop.ProbeGameSurfaceRebuilds;
            for(int i=0;i<3;i++)yield return WaitGameFrame("performance stable");
            Check("performance mode repeated actual frames do not rebuild the stable target",desktop.ProbeGameSurfaceRebuilds==alloc&&ReferenceEquals(surface,desktop.ProbeSurface));
            ReadSurface("game-quality-upgraded.png");

            desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Лавка");yield return Click("Витрина электроники");Page("Equipment");
            yield return Click("Устройство "+EquipmentCatalog.StarterPc);yield return Click("Действие с устройством");
            Check("switch to already-owned starter resets unsupported quality and charges nothing",
                service.Profile.EquippedEquipmentId(EquipmentCategory.PC)==EquipmentCatalog.StarterPc&&service.Profile.GameQualityHeight==0&&
                service.Profile.Balance==initial-price&&new CareerService(store).Profile.GameQualityHeight==0);
            yield return Click("Окно игры");Page("Practice");yield return Click("Графика тренировки");
            Check("expensive owned but unequipped PC cannot enable 720",!ButtonNamed("Качество КОНТУРА 720").IsInteractable()&&TextContains("Выбрано: Авто"));
            yield return Click("Закрыть графику Контура");yield return Click("Начать тренировочный раунд");yield return WaitGameFrame("downgraded");
            CheckActualGameBudget("downgraded");Check("downgraded still uses same actual surface object",ReferenceEquals(surface,desktop.ProbeSurface));
            desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Студия");yield return Click("Начать эфир");
            var live=service.ActiveSession;
            Check("normal free stream starts without mandatory mini-game",live!=null&&!live.UsesFps);
            yield return Click("Открыть КОНТУР");Page("Live");
            yield return Click("Графика в эфире");Check("same settings modal is real during a live open game",desktop.HasSystemPopup&&TextContains("Выбрано: Авто")&&ReferenceEquals(live,service.ActiveSession));
            yield return Click("Качество КОНТУРА 432");
            Check("live mode applies selected preset without replacing show or charging",ReferenceEquals(live,service.ActiveSession)&&
                new CareerService(store).Profile.GameQualityHeight==432&&service.Profile.Balance==initial-price);
            yield return Click("Закрыть графику Контура");Page("Live");
            Check("game settings modal never ends broadcast",ReferenceEquals(live,service.ActiveSession)&&service.FinishStream());
            yield return null;
        }
    }
}
#endif
