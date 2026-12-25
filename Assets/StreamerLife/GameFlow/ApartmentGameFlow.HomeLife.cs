using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // The apartment swaps physical anchors, not careers. The held portion is restored from the
    // persisted domain flag and never inferred from the presence of a model or moving hand.
    public sealed partial class ApartmentGameFlow
    {
        Transform lifeBed,lifeShelf,lifeDoor;Quaternion closedDoor;
        int pickupSlot=-1;bool sleepPose;Vector3 sleepOrigin;Quaternion sleepFacing;
        float doorAmount;bool doorOpen,choosingSleep;
        readonly HomeGesture gesture=new HomeGesture();
        readonly GameObject[] shelfFood=new GameObject[3];
        GameObject leftHand,rightHand,meal;
        FoodPortionVisual mealView;
        Transform spoon;Vector3 restingSpoon;Quaternion restingSpoonRot;
        int sleepHours=6,cachedEnergy=-1,cachedHunger=-1,cachedMinute=-1;
        string needsText,priorGoal;
        Vector3 pickupOrigin;
        bool lifeHandsRaised;
        partial void BindHomeLife(Transform bedSide,Transform fridgeShelf,Transform fridgeDoor)
        {
            ResetHousePresentation();
            lifeBed=bedSide;lifeShelf=fridgeShelf;lifeDoor=fridgeDoor;closedDoor=lifeDoor!=null?lifeDoor.localRotation:Quaternion.identity;
            WorldActionTarget.Bind(bedSide,ApartmentAction.SleepBed);
            WorldActionTarget.Bind(fridgeDoor,ApartmentAction.FridgeDoor);
            aimHint.Invalidate();
        }
        void RemoveItem(ref GameObject obj)
        {if(obj!=null){obj.SetActive(false);Destroy(obj);obj=null;}}
        void ClearMeal()
        {
            if(spoon!=null&&meal!=null)spoon.SetParent(meal.transform,true);
            spoon=null;mealView=null;RemoveItem(ref meal);
        }
        void ResetHousePresentation()
        {
            if(lifeDoor!=null)lifeDoor.localRotation=closedDoor;
            RestoreSleepPose();pickupSlot=-1;doorOpen=false;doorAmount=0;choosingSleep=false;gesture.Stop();
            // At scene teardown Unity may destroy the separate overlay Canvas first.
            // SetSleepFade itself also checks the actual Unity Image, not this C# wrapper.
            overlay?.SetSleepFade(0);
            ClearMeal();RemoveItem(ref leftHand);RemoveItem(ref rightHand);lifeHandsRaised=false;
            for(int i=0;i<shelfFood.Length;i++)RemoveItem(ref shelfFood[i]);
        }
        static float Ease(float a,float b,float x){float t=Mathf.InverseLerp(a,b,x);return t*t*(3-2*t);}
        string HomeHint(ApartmentAction action)
        {
            switch(action)
            {
                case ApartmentAction.SleepBed:return "E   Отдохнуть · выбрать длительность";
                case ApartmentAction.FridgeDoor:return doorOpen?"E   Закрыть холодильник":"E   Открыть холодильник";
                case ApartmentAction.FridgeFood:return !doorOpen?null:Career.Profile.HoldingFood?"F   Съесть порцию в руке":"E   Взять творог с полки";
                default:return ApartmentPresentation.Hint(action,Career.Profile);
            }
        }
        bool cachedLive;
        string HomeHudGoal(string goal)
        {
            if(lifeShelf==null||Career.Profile==null)return goal;
            bool live=Career.IsBroadcastLive;
            int e=Mathf.RoundToInt((float)Career.Energy01*100),h=Mathf.RoundToInt((float)Career.Hunger01*100);
            int m=(int)(Math.Floor(Career.WorldMinutes)%1440);
            if(e!=cachedEnergy||h!=cachedHunger||m!=cachedMinute||goal!=priorGoal||live!=cachedLive)
            {
                priorGoal=goal;cachedEnergy=e;cachedHunger=h;cachedMinute=m;cachedLive=live;
                string strip=(m/60).ToString("00")+":"+(m%60).ToString("00")+"   ·   Энергия "+e+"%   ·   Голод "+h+"%";
                needsText=string.IsNullOrEmpty(goal)?strip:goal+"\n"+strip;
                if(live)needsText="В ЭФИРЕ · ПК оставлен включённым\n"+needsText;
            }
            return needsText;
        }
        bool HomeUse(ApartmentAction action,Transform hit)
        {
            if(gesture.Kind!=HomeGestureKind.None||choosingSleep)return false;
            if(action==ApartmentAction.FridgeDoor)
            {
                doorOpen=!doorOpen;aimHint.Invalidate();
                if(doorOpen&&Career.Profile.FridgePortions<=0)Notify("Холодильник пуст. Еду можно заказать в магазине на компьютере.");return true;
            }
            if(action==ApartmentAction.FridgeFood)
            {
                if(!doorOpen||doorAmount<.72f||lifeShelf==null||Career.Profile.HoldingFood||Career.Profile.FridgePortions<=0)return false;
                if(Career.Profile.ActiveDeliveryStatus==OrderStatus.Carried){Notify("Сначала поставь посылку.");return false;}
                var delta=Player.Eyes.transform.position-lifeShelf.position;
                if(!FridgeAccessGeometry.WithinReach(delta.x,delta.z))
                {Notify("Подойди немного ближе к полке.");return false;}
                pickupSlot=Array.FindIndex(shelfFood,o=>o!=null&&o.transform==hit);if(pickupSlot<0)return false;
                pickupOrigin=hit.position;Player.Stop();gesture.Start(HomeGestureKind.Take);return true;
            }
            if(action==ApartmentAction.SleepBed)
            {
                if(Career.ActiveSession!=null){Notify("Сначала закончи эфир.");return false;}
                if(Career.Profile.HoldingFood){Notify("Сначала съешь порцию в руке (F).");return false;}
                if(Career.Energy01>=.97){Notify("Ты уже выспался.");return false;}
                choosingSleep=true;Player.Stop();sleepHours=6;return true;
            }
            return false;
        }
        void RestoreSleepPose()
        {
            if(!sleepPose)return;
            if(Player!=null&&Player.Eyes!=null)Player.Eyes.transform.SetPositionAndRotation(sleepOrigin,sleepFacing);
            sleepPose=false;
        }
        void ProjectFoodOnShelf()
        {
            if(lifeShelf==null||Career.Profile==null)return;
            int visible=Mathf.Min(shelfFood.Length,Career.Profile.FridgePortions),count=0;
            for(int i=0;i<shelfFood.Length;i++)if(shelfFood[i]!=null)
            {if(count>=visible)RemoveItem(ref shelfFood[i]);else count++;}
            for(int i=0;i<shelfFood.Length&&count<visible;i++)
            {
                if(shelfFood[i]!=null)continue;
                var o=FoodPortionVisual.Create(lifeShelf,CareerProfile.FridgeFoodId);if(o==null)break;
                o.transform.localPosition=new Vector3(FridgeAccessGeometry.PortionLateral(i),FridgeAccessGeometry.PortionY,FridgeAccessGeometry.PortionDepth(i));
                o.transform.localRotation=Quaternion.Euler(0,5*i-5,0);
                var box=o.AddComponent<BoxCollider>();box.size=new Vector3(.092f,.057f,.076f);
                WorldActionTarget.Bind(o.transform,ApartmentAction.FridgeFood);shelfFood[i]=o;count++;
            }
        }
        void PinMeal(GameObject o)
        {
            meal=o;if(meal==null)return;
            mealView=meal.GetComponent<FoodPortionVisual>();spoon=mealView!=null?mealView.Spoon:null;
            if(spoon!=null){restingSpoon=spoon.localPosition;restingSpoonRot=spoon.localRotation;}
        }
        void TakeActualVisual()
        {
            if(pickupSlot<0||pickupSlot>=shelfFood.Length||shelfFood[pickupSlot]==null)return;
            var o=shelfFood[pickupSlot];shelfFood[pickupSlot]=null;pickupSlot=-1;
            if(o.TryGetComponent<BoxCollider>(out var box))box.enabled=false;
            o.transform.SetParent(Player.Eyes.transform,true);PinMeal(o);
        }
        void GetHands()
        {
            var eye=Player.Eyes.transform;
            if(leftHand==null)leftHand=FirstPersonHandVisual.Create(eye,false);
            if(rightHand==null)rightHand=FirstPersonHandVisual.Create(eye,true);
        }
        void EnsureMeal()
        {
            if(meal!=null)return;
            PinMeal(FoodPortionVisual.Create(Player.Eyes.transform,CareerProfile.FridgeFoodId));
        }
        void PresentHands(bool active)
        {
            if(!active)
            {
                if(lifeHandsRaised){if(leftHand!=null)leftHand.SetActive(false);if(rightHand!=null)rightHand.SetActive(false);lifeHandsRaised=false;}
                if(meal!=null&&meal.activeSelf)meal.SetActive(false);return;
            }
            var k=gesture.Kind;float t=gesture.Phase;bool take=k==HomeGestureKind.Take,eat=k==HomeGestureKind.Eat;
            if(!Career.Profile.HoldingFood&&!eat&&!take){ClearMeal();PresentHands(false);return;}
            GetHands();lifeHandsRaised=true;
            var eye=Player.Eyes.transform;
            var left=new Vector3(-.17f,-.215f,.36f);var right=new Vector3(.22f,-.29f,.37f);
            var food=left+new Vector3(.032f,.041f,.043f);
            if(take)
            {
                var shelfLocal=eye.InverseTransformPoint(pickupOrigin);
                float reach=t<.56f?Ease(0,.56f,t):1-Ease(.56f,.95f,t);
                left=Vector3.Lerp(left,shelfLocal-new Vector3(.033f,.04f,.04f),reach);
                food=Vector3.Lerp(food,shelfLocal,reach);
            }
            float open=0,bite=0,reachFood=0,reachMouth=0;
            if(eat)
            {
                // Peel lid, dip scoop, lift to mouth, swallow, lower and put the packaging away.
                open=Ease(.05f,.29f,t);bite=Ease(.59f,.74f,t);
                reachFood=Ease(.04f,.34f,t)*(1-Ease(.80f,.97f,t));
                reachMouth=Ease(.44f,.69f,t)*(1-Ease(.74f,.89f,t));
                food+=new Vector3(.036f,.033f,.012f)*Ease(0,.30f,t);
                right=Vector3.Lerp(right,food+new Vector3(.027f,.02f,-.009f),reachFood);
                right=Vector3.Lerp(right,new Vector3(.075f,-.093f,.173f),reachMouth);
                float lower=Ease(.83f,1,t);
                food.y-=.22f*lower;left.y-=.22f*lower;right.y-=.15f*lower;
            }
            if(leftHand!=null){leftHand.SetActive(true);leftHand.transform.localPosition=left;leftHand.transform.localRotation=Quaternion.Euler(-17,13,-15);}
            if(rightHand!=null){rightHand.SetActive(eat);rightHand.transform.localPosition=right;rightHand.transform.localRotation=Quaternion.Euler(-10-24*reachMouth,-24-31*reachFood,16);}
            if(Career.Profile.HoldingFood||eat)
            {
                EnsureMeal();if(meal!=null)
                {
                    meal.SetActive(true);meal.transform.localPosition=food;meal.transform.localRotation=Quaternion.Euler(4+8*reachMouth,-10,7);
                    mealView?.SetOpen(open);mealView?.SetBite(bite);
                    if(spoon!=null)
                    {
                        if(eat&&t>.30f){spoon.position=eye.TransformPoint(right+new Vector3(-.010f,.01f,.036f));spoon.rotation=eye.rotation*Quaternion.Euler(-9-18*reachMouth,-30,-10);}
                        else{spoon.localPosition=restingSpoon;spoon.localRotation=restingSpoonRot;}
                    }
                }
            }
        }
        void TickHouseWorld(float dt)
        {
            if(lifeDoor!=null&&doorAmount!=(doorOpen?1:0))
            {
                doorAmount=Mathf.MoveTowards(doorAmount,doorOpen?1:0,dt*(prefs.ReducedMotion?6:2.65f));
                lifeDoor.localRotation=closedDoor*Quaternion.Euler(0,85*Mathf.SmoothStep(0,1,doorAmount),0);
                aimHint.Invalidate();
            }
            ProjectFoodOnShelf();
        }
        // true means the gesture owns walking input this frame. Career + awake clock have one owner.
        internal bool TryEatFromHand()
        {
            if(!initialized||!focused||IsPaused||Mode!=ApartmentMode.Walking||choosingSleep||
               gesture.Kind!=HomeGestureKind.None||!Career.Profile.HoldingFood)return false;
            Player.Stop();gesture.Start(HomeGestureKind.Eat);return true;
        }
        internal bool TryConfirmSleep()
        {
            if(!initialized||!focused||IsPaused||Mode!=ApartmentMode.Walking||!choosingSleep||
                gesture.Kind!=HomeGestureKind.None||Career.ActiveSession!=null||Career.Profile.HoldingFood||Career.Energy01>=.97)return false;
            choosingSleep=false;sleepPose=true;sleepOrigin=Player.Eyes.transform.position;sleepFacing=Player.Eyes.transform.rotation;
            gesture.Start(HomeGestureKind.Sleep);return true;
        }
        bool HouseInput(float dt,ref string hint)
        {
            if(choosingSleep)
            {
                if(Input.GetKeyDown(KeyCode.LeftArrow))sleepHours=Math.Max(4,sleepHours-2);
                if(Input.GetKeyDown(KeyCode.RightArrow))sleepHours=Math.Min(8,sleepHours+2);
                hint="← / →   "+sleepHours+" ч сна   ·   Enter   лечь   ·   Esc   отмена";
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))TryConfirmSleep();
                return true;
            }
            if(Input.GetKeyDown(KeyCode.F))TryEatFromHand();
            if(gesture.Kind==HomeGestureKind.None){PresentHands(true);return false;}
            bool mark=gesture.Step(dt,prefs.ReducedMotion);var k=gesture.Kind;float t=gesture.Phase;
            if(k==HomeGestureKind.Sleep)
            {
                float alpha=Ease(.02f,.44f,t)*(1-Ease(.62f,.98f,t));overlay.SetSleepFade(alpha);
                if(!prefs.ReducedMotion&&lifeBed!=null&&sleepPose)
                {
                    var eye=Player.Eyes.transform;
                    var toward=Vector3.ProjectOnPlane(lifeBed.position-sleepOrigin,Vector3.up).normalized;
                    var pos=sleepOrigin+(toward*.12f+Vector3.down*.18f)*alpha;
                    if(SeatTrajectory.SegmentClear(eye.position,pos))eye.position=pos;
                    eye.rotation=Quaternion.Slerp(sleepFacing,sleepFacing*Quaternion.Euler(14,0,-4),alpha);
                }
                hint=null;
            }
            else hint=k==HomeGestureKind.Take?"Берёшь порцию с полки":"Ешь творог";
            if(mark)
            {
                bool ok=k==HomeGestureKind.Take?Career.TakeFridgePortion():k==HomeGestureKind.Eat?Career.EatHeldPortion():Career.SleepHours(sleepHours);
                if(!Saved(ok)){RestoreSleepPose();gesture.Stop();overlay.SetSleepFade(0);PresentHands(false);return true;}
                if(k==HomeGestureKind.Take)TakeActualVisual();
                aimHint.Invalidate();
            }
            PresentHands(k!=HomeGestureKind.Sleep);
            if(t>=1f)
            {
                RestoreSleepPose();gesture.Stop();overlay.SetSleepFade(0);
                if(k==HomeGestureKind.Eat)ClearMeal();
                Notify(k==HomeGestureKind.Sleep?"Проснулся. Энергия "+Mathf.RoundToInt((float)Career.Energy01*100)+"%":
                    k==HomeGestureKind.Eat?"Порция съедена.":"F   Съесть порцию");
            }
            return true;
        }
        bool HouseEsc()
        {
            if(choosingSleep){choosingSleep=false;return true;}
            if(gesture.Kind==HomeGestureKind.None)return false;
            RestoreSleepPose();gesture.Stop();overlay.SetSleepFade(0);PresentHands(false);aimHint.Invalidate();return true;
        }
    }
}
