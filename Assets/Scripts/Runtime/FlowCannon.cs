using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    public sealed partial class FlowGame
    {
        bool cannonActive;
        internal bool CannonBusy=>cannonActive;

        // GetRandomPixelTargets (9261): count target objects once, not their total HP.
        internal static int CannonCount(int count,float factor) =>
            count<=0 || !(factor>0) ? 0 : Math.Max(1,Mathf.RoundToInt(count*factor));

        internal static List<PixelCell> SelectCannonTargets(FlowBoard source,HashSet<PixelCell> claimed,
            float factor,Func<int,int> pick)
        {
            var candidates=new List<PixelCell>();
            var groups=new Dictionary<BigBoardBlock,List<PixelCell>>();
            for(int x=0;x<source.Width;x++)
            for(int y=0;y<source.Height;y++)
            {
                var c=source.CellAt(x,y);
                if(c==null || c.IsCleared || c.ColorId<0 || c.Kind=="WallTopBlockDef" ||
                   c.Kind=="KeyTopBlockDef" || claimed.Contains(c))continue;
                if(c.Group==null)candidates.Add(c);
                else
                {
                    if(!groups.TryGetValue(c.Group,out var cells))
                        groups[c.Group]=cells=new List<PixelCell>();
                    cells.Add(c);
                }
            }
            foreach(var group in source.BigBlocks)
                if(groups.TryGetValue(group,out var cells))candidates.Add(cells[0]);
            var targets=new List<PixelCell>();
            int shots=CannonCount(candidates.Count,factor);
            while(candidates.Count>0 && shots-->0)
            {
                int i=pick(candidates.Count);
                var target=candidates[i];
                if(target.Group!=null)
                {
                    var pool=groups[target.Group];
                    targets.Add(pool[pool.Count-1]);
                    pool.RemoveAt(pool.Count-1);
                    if(pool.Count>0)continue;
                }
                else targets.Add(target);
                // RemoveRandomPixelAt (9263) swaps the last element into the chosen slot.
                candidates[i]=candidates[candidates.Count-1];
                candidates.RemoveAt(candidates.Count-1);
            }
            return targets;
        }

        void ActivateCannon()
        {
            if(!CanUseBooster(BoosterKind.Blaster) || ui.IsScreenTransitioning)return;
            var targets=SelectCannonTargets(board,pickupClaims,Schedule.cannon.factorPixelBreak,
                count=>UnityEngine.Random.Range(0,count));
            if(targets.Count==0 || !ConsumeBooster(BoosterKind.Blaster))return;
            cannonActive=true;
            ui.UpdateAll();
            StartCoroutine(Cannon(attemptId,targets));
        }

        // BreakPixelTarget (9262): Tier 1 Queue -> Tier 2 Waiting Tray (left-to-right per RID 10176)
        // -> Tier 3 Board BoxCells (PixelBoardActions.ExtractBoxCellValue RID 9129), independently
        // for normal color and for FireBox on broken frozen pixels.
        internal static bool SpendCannonHit(FlowQueue line,List<QueuePiece> slots,int color,bool frozen,bool broken,
            Func<int,int> pick,List<QueuePiece> boxCells=null)
        {
            bool Spend(bool fire)
            {
                if(line.SpendCannonUnit(color,pick,fire))return true;
                var owner=slots.Find(p=>FlowQueue.CannonMatch(p,color,fire));
                if(owner!=null){owner.UnitsLeft--;return true;}
                if(boxCells!=null)
                {
                    var cellBox=boxCells.Find(p=>FlowQueue.CannonMatch(p,color,fire));
                    if(cellBox!=null)
                    {
                        cellBox.UnitsLeft--;
                        return true;
                    }
                }
                return false;
            }
            bool matched=Spend(false);
            if(frozen && broken)matched=Spend(true) || matched;
            return matched;
        }

        void BreakCannonPixel(PixelCell cell)
        {
            if(cell.IsCleared || pickupClaims.Contains(cell))return;
            bool frozen=cell.Kind=="FrozenTopBlockDef";
            int cookieRevision=board.CookieRevision;
            int obstacleRevision=board.ObstacleRevision;
            int bigBlockRevision=board.BigBlockRevision;
            board.CompletePickup(cell,false);
            SpendCannonHit(queue,tray,cell.ColorId,frozen,cell.IsCleared,n=>UnityEngine.Random.Range(0,n));
            removedCount++;
            if(board.CookieRevision!=cookieRevision || board.ObstacleRevision!=obstacleRevision ||
               board.BigBlockRevision!=bigBlockRevision)
            {
                if(board.CookieRevision!=cookieRevision || board.ObstacleRevision!=obstacleRevision)
                    Audio.Play(FlowAudio.Cue.Unlock);
                ui.RedrawBoardPixels();
            }
            else
            {
                ui.PaintCell(cell);
                RepaintRevealedNeighbor(cell.X-1,cell.Y);
                RepaintRevealedNeighbor(cell.X+1,cell.Y);
                RepaintRevealedNeighbor(cell.X,cell.Y-1);
                RepaintRevealedNeighbor(cell.X,cell.Y+1);
                ui.FlushBoard();
            }
            ui.UpdateAll();
        }

        void RepaintRevealedNeighbor(int x,int y)
        {
            var n=board.CellAt(x,y);
            if(n!=null && !n.IsCleared && n.Kind=="HiddenTopBlockDef")ui.PaintCell(n);
        }

        // CanonFireAnimation (10994): appear (0.55s) -> looping shoot SFX & 1 shot/delayBetweenFire ->
        // stop shoot SFX, play disappear SFX, wait delayDisappear (1.1s) & all bullets landed.
        IEnumerator Cannon(int id,List<PixelCell> targets)
        {
            bool Current()=>id==attemptId && playing && !loading && !completed;
            var config=Schedule.cannon;
            FlowUI.GunView view=null;
            try
            {
                view=ui.CreateGun();
                Audio.EventSound("sfx_Ingame_Streak_Gun_appear");
                float clock=0,next=config.delayAppear;
                int fired=0,landed=0;
                float end=float.PositiveInfinity;
                while(Current())
                {
                    yield return null;
                    if(!Current())yield break;
                    if(ui.IsPaused || ui.IsScreenTransitioning)continue;
                    clock+=Time.deltaTime;
                    if(fired<targets.Count && clock>=next)
                    {
                        if(fired==0)Audio.StartEventLoop("sfx_Ingame_Streak_Gun_shoot");
                        var pixel=targets[fired++];
                        view.Fire(pixel,clock,config.speed,1f-(float)fired/targets.Count);
                        next=clock+config.delayBetweenFire;
                    }
                    landed+=view.Tick(clock,BreakCannonPixel);
                    if(fired==targets.Count && clock>=next && float.IsPositiveInfinity(end))
                    {
                        Audio.StopEventLoop();
                        Audio.EventSound("sfx_Ingame_Streak_Gun_disappear");
                        view.Hide(clock);
                        end=clock+config.delayDisappear;
                    }
                    if(landed==targets.Count && clock>=end)break;
                }
            }
            finally
            {
                Audio.StopEventLoop();
                view?.Dispose();
                if(id==attemptId)cannonActive=false;
            }
            if(!Current())yield break;
            ui.RedrawBoardPixels();
            if(board.Remaining==0)FinishWin();
            else ui.UpdateAll();
        }
    }
}
