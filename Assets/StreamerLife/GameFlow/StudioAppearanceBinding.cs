using System;

namespace StreamerLifeTrue
{
    // Projection-only memoization. Preferences and purchases live in the career, never in the room.
    // Repainting six materials or restarting the microphone tween each frame would produce both
    // garbage and a microphone that never quite arrives. Only send an edge to the underlying rigs.
    internal sealed class StudioAppearanceBinding
    {
        readonly Action<int> paintWall, finishDesk;
        readonly Action<bool> moveMic;
        int wall = -1, desk = -1;
        bool? live;
        public StudioAppearanceBinding(Action<int> wallPaint, Action<int> deskFinish, Action<bool> micPose)
        { paintWall=wallPaint;finishDesk=deskFinish;moveMic=micPose; }

        public void Apply(int wallIndex,int deskIndex,bool actuallyLive,bool microphoneReplaced)
        {
            if(wall!=wallIndex){paintWall?.Invoke(wallIndex);wall=wallIndex;}
            if(desk!=deskIndex){finishDesk?.Invoke(deskIndex);desk=deskIndex;}
            if(live != actuallyLive || microphoneReplaced)
            {moveMic?.Invoke(actuallyLive);live=actuallyLive;}
        }
    }
}
