using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    public sealed partial class FlowGame
    {
        int pendingCannonActions,gunUsesThisTurn;
        bool cannonActive => pendingCannonActions>0;
        internal bool HasPendingProgressAction => cannonActive || ui.PendingGunBlockers>0;
        const string GunStatsKey="FLow.Gun.Stats";
        [Serializable] sealed class GunStats
        {
            public int gunUses,paidUses;
            public int boosterId,delta,balance,level;
        }
        static GunStats ReadGunStats() => JsonUtility.FromJson<GunStats>(PlayerPrefs.GetString(GunStatsKey,"{}")) ?? new GunStats();
        void RecordGunUse(bool trial,int balance)
        {
            var stats=ReadGunStats();
            if(stats.gunUses<int.MaxValue)stats.gunUses++;
            if(gunUsesThisTurn<int.MaxValue)gunUsesThisTurn++;
            if(!trial)
            {
                if(stats.paidUses<int.MaxValue)stats.paidUses++;
                stats.boosterId=4;
                stats.delta=-1;
                stats.balance=balance;
                stats.level=levelNumber;
            }
            PlayerPrefs.SetString(GunStatsKey,JsonUtility.ToJson(stats));
        }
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

        void ActivateCannon() => RequestGun(false);

        void RequestGun(bool confirmed)
        {
            const BoosterKind kind=BoosterKind.Blaster;
            if(!playing || completed || loading || board==null || queue==null)return;
            if(!BoosterUnlocked(kind)){ui.GunMessage("Unlocks at Level "+BoosterLevel(kind));return;}
            if(HasPendingProgressAction || ui.IsScreenTransitioning || speedAdPending || Targeting.HasValue)
            {
                ui.GunMessage("Please wait for the current action to finish.");
                return;
            }
            bool trial=freeTrial==kind;
            if(ui.IsPaused || (!trial && !CanUseBooster(kind)))return;
            int id=attemptId;
            if(!confirmed && !trial && PlayerPrefs.GetInt("FLow.BoosterConfirm",0)!=0)
            {
                ui.ConfirmGun(()=>{if(id==attemptId)RequestGun(true);});
                return;
            }
            // 10253 commits inventory before 10254 starts the animation, even for an empty list.
            if(!ConsumeBooster(kind))return;
            pendingCannonActions++;
            StartCoroutine(Cannon(id));
        }

        // BreakPixelTarget (9262): Tier 1 Queue -> Tier 2 Waiting Tray (left-to-right per RID 10176)
        // -> Tier 3 Board BoxCells (PixelBoardActions.ExtractBoxCellValue RID 9129), independently
        // for normal color and for FireBox on broken frozen pixels.
        internal static bool SpendCannonHit(FlowQueue line,List<QueuePiece> slots,int color,bool frozen,bool broken,
            Func<int,int> pick,FlowBoard source)
        {
            int locks=0;
            bool Spend(bool fire)
            {
                if(line.SpendCannonUnit(color,pick,fire,out var depleted))
                {
                    if(depleted!=null)
                    {
                        source.RegisterBoxPicked(1);
                        if(depleted.NeedsKnifeRemoval(source.KeysObtained))locks++;
                    }
                    return true;
                }
                var owner=slots.Find(p=>FlowQueue.CannonMatch(p,color,fire));
                if(owner==null)return source.SpendBoardBox(color,fire,ref locks);
                if(--owner.UnitsLeft==0)
                {
                    if(owner.NeedsKnifeRemoval(source.KeysObtained))locks++;
                    if(owner.LinkGroupId!=0)
                    {
                        int group=owner.LinkGroupId;
                        foreach(var partner in slots)
                            if(partner!=null && partner.LinkGroupId==group)partner.LinkGroupId=0;
                    }
                }
                return true;
            }
            bool matched=Spend(false);
            if(frozen && broken)matched=Spend(true) || matched;
            if(locks>0)
            {
                int before=source.InitialKeys;
                source.RemoveKnivesForDisabledLockBoxes(locks);
                // Converted levels use cumulative key thresholds, not individual knife orders.
                if(source.InitialKeys<before)line.AdjustLockThresholds(source.InitialKeys);
            }
            return matched;
        }

        static bool BreakCannonPixel(PixelCell cell, FlowBoard source, FlowQueue line,
            List<QueuePiece> slots, HashSet<PixelCell> claims, Func<int,int> pick)
        {
            if(cell.IsCleared || claims.Contains(cell))return false;
            bool frozen=cell.Kind=="FrozenTopBlockDef";
            source.CompletePickup(cell,false);
            SpendCannonHit(line,slots,cell.ColorId,frozen,cell.IsCleared,pick,source);
            return true;
        }

        void BreakCannonPixel(PixelCell cell)
        {
            int knifeRevision=board.KnifeRevision;
            int cookieRevision=board.CookieRevision;
            int obstacleRevision=board.ObstacleRevision;
            int bigBlockRevision=board.BigBlockRevision;
            if(!BreakCannonPixel(cell,board,queue,tray,pickupClaims,n=>UnityEngine.Random.Range(0,n)))return;
            removedCount++;
            if(board.KnifeRevision!=knifeRevision || board.CookieRevision!=cookieRevision || board.ObstacleRevision!=obstacleRevision ||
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
        IEnumerator Cannon(int id)
        {
            bool Current()=>id==attemptId && playing && !loading && !completed;
            var config=Schedule.cannon;
            FlowUI.GunView view=null;
            try
            {
                ui.UpdateAll();
                var targets=SelectCannonTargets(board,pickupClaims,config.factorPixelBreak,
                    count=>UnityEngine.Random.Range(0,count));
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
                        view.Fire(pixel,clock,config.speed,(float)(targets.Count-fired)/targets.Count);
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
                if(id==attemptId)
                {
                    pendingCannonActions=Math.Max(0,pendingCannonActions-1);
                    Audio.StopEventLoop();
                }
                view?.Dispose();
            }
            if(!Current())yield break;
            ui.RedrawBoardPixels();
            if(board.Remaining==0)FinishWin();
            else ui.UpdateAll();
        }
    }
}
