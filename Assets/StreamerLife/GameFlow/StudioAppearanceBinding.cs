using System;

namespace StreamerLifeTrue
{
    // Projection-only memoization. Preferences and purchases live in the career, never in the room.
    // Repainting six materials or restarting the microphone tween each frame would produce both
    // garbage and a microphone that never quite arrives. Only send an edge to the underlying rigs.
    internal sealed class StudioAppearanceBinding
    {
        readonly Action<int> paintWall, finishDesk, finishFloor, paintCeiling, finishCurtain;
        readonly Action<bool> moveMic;
        int wall = -1, desk = -1, floor = -1, ceiling = -1, curtain = -1;
        bool? live;
        public StudioAppearanceBinding(Action<int> wallPaint, Action<int> deskFinish, Action<bool> micPose, Action<int> floorFinish = null, Action<int> ceilingPaint = null, Action<int> curtainFinish = null)
        { paintWall=wallPaint;finishDesk=deskFinish;moveMic=micPose;finishFloor=floorFinish;paintCeiling=ceilingPaint;finishCurtain=curtainFinish; }

        public bool Apply(int wallIndex,int deskIndex,bool actuallyLive,bool microphoneReplaced,int floorIndex=0,int ceilingIndex=0,int curtainIndex=0)
        {
            bool deskChanged=desk!=deskIndex;
            if(wall!=wallIndex){paintWall?.Invoke(wallIndex);wall=wallIndex;}
            if(deskChanged){finishDesk?.Invoke(deskIndex);desk=deskIndex;}
            if(floor!=floorIndex){finishFloor?.Invoke(floorIndex);floor=floorIndex;}
            if(ceiling!=ceilingIndex){paintCeiling?.Invoke(ceilingIndex);ceiling=ceilingIndex;}
            if(curtain!=curtainIndex){finishCurtain?.Invoke(curtainIndex);curtain=curtainIndex;}
            if(live != actuallyLive || microphoneReplaced)
            {moveMic?.Invoke(actuallyLive);live=actuallyLive;}
            return deskChanged;
        }
    }
}
