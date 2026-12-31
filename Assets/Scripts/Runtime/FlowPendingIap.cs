using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Exact 0.68 PendingIAPHandler (RID 7196-7225) & UserProfile.AddIapProfile (RID 6942).
    [Serializable]
    internal sealed class PendingIapRecord
    {
        public string transactionId;
        public string productId;
        public string receiptLabel;
        public int offerIndex;
        public int choice;
        public int[] prizeTypes;
        public int[] prizeAmounts;
        public bool deferred;
    }

    [Serializable]
    internal sealed class PendingIapQueuePayload
    {
        public List<PendingIapRecord> items = new List<PendingIapRecord>();
    }

    [Serializable]
    internal sealed class GrantedTransactionsPayload
    {
        public List<string> ids = new List<string>();
    }

    [Serializable]
    internal sealed class IapProfileRecord
    {
        public bool isPayer;
        public int purchaseCount;
        public string firstPurchaseUtc;
        public string lastPurchaseUtc;
        public List<string> products = new List<string>();
    }

    public sealed partial class FlowGame
    {
        internal const string PlayGamesAvatarProductId = "foodhunt_reward_avatar";
        internal const string PlayGamesFrameAvatarProductId = "foodhunt_reward_frame_avatar";
        internal const int PlayGamesAvatarRewardId = 24;       // RID 7221: type 0x0f (15), value 0x18 (24)
        internal const int PlayGamesFrameRewardId = 9;         // RID 7221: type 0x10 (16), value 0x09 (9)
        internal const string GrantedTransactionsKey = LiveKey + ".iap.grantedTx";
        internal const string IapProfileKey = LiveKey + ".iap.profile";

        // RID 7205: PendingIAPHandler.IsPlayGamesRewardProduct
        internal static bool IsPlayGamesRewardProduct(string productId) =>
            string.Equals(productId, PlayGamesAvatarProductId, StringComparison.Ordinal) ||
            string.Equals(productId, "SpecialAvatar", StringComparison.Ordinal) ||
            string.Equals(productId, PlayGamesFrameAvatarProductId, StringComparison.Ordinal) ||
            string.Equals(productId, "SpecialFrameAvatar", StringComparison.Ordinal);

        // RID 7221: PendingIAPHandler.TryCreatePlayGamesProfileReward
        internal static bool TryCreatePlayGamesProfileReward(string productId, out Prize reward)
        {
            if (string.Equals(productId, PlayGamesFrameAvatarProductId, StringComparison.Ordinal) ||
                string.Equals(productId, "SpecialFrameAvatar", StringComparison.Ordinal))
            {
                reward = new Prize(16, PlayGamesFrameRewardId);
                return true;
            }
            if (string.Equals(productId, PlayGamesAvatarProductId, StringComparison.Ordinal) ||
                string.Equals(productId, "SpecialAvatar", StringComparison.Ordinal))
            {
                reward = new Prize(15, PlayGamesAvatarRewardId);
                return true;
            }
            reward = default;
            return false;
        }

        private PendingIapQueuePayload LoadPendingIapQueue()
        {
            foreach (var key in new[] { PendingIapKey, PendingIapKey + ".mirror" })
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                string raw = PlayerPrefs.GetString(key, "");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "{}") continue;
                try
                {
                    if (raw.Contains("\"items\""))
                    {
                        var q = JsonUtility.FromJson<PendingIapQueuePayload>(raw);
                        if (q?.items != null)
                        {
                            if (key != PendingIapKey) { PlayerPrefs.SetString(PendingIapKey, raw); PlayerPrefs.Save(); }
                            return q;
                        }
                    }
                    // Backward-compatible migration from legacy single PendingIapRecord.
                    var single = JsonUtility.FromJson<PendingIapRecord>(raw);
                    if (single != null && !string.IsNullOrEmpty(single.productId))
                    {
                        var q = new PendingIapQueuePayload();
                        q.items.Add(single);
                        if (key != PendingIapKey) { PlayerPrefs.SetString(PendingIapKey, JsonUtility.ToJson(q)); PlayerPrefs.Save(); }
                        return q;
                    }
                }
                catch (ArgumentException) { }
            }
            return new PendingIapQueuePayload();
        }

        private void SavePendingIapQueue(PendingIapQueuePayload queue)
        {
            if (queue == null || queue.items == null || queue.items.Count == 0)
            {
                PlayerPrefs.DeleteKey(PendingIapKey);
                PlayerPrefs.DeleteKey(PendingIapKey + ".mirror");
            }
            else
            {
                string payload = JsonUtility.ToJson(queue);
                PlayerPrefs.SetString(PendingIapKey, payload);
                PlayerPrefs.SetString(PendingIapKey + ".mirror", payload);
            }
            PlayerPrefs.Save();
        }

        private GrantedTransactionsPayload LoadGrantedTransactions()
        {
            foreach (var key in new[] { GrantedTransactionsKey, GrantedTransactionsKey + ".mirror" })
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                string raw = PlayerPrefs.GetString(key, "");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "{}") continue;
                try
                {
                    var p = JsonUtility.FromJson<GrantedTransactionsPayload>(raw);
                    if (p?.ids != null)
                    {
                        if (key != GrantedTransactionsKey) { PlayerPrefs.SetString(GrantedTransactionsKey, raw); PlayerPrefs.Save(); }
                        return p;
                    }
                }
                catch (ArgumentException) { }
            }
            return new GrantedTransactionsPayload();
        }

        // RID 7207: PendingIAPHandler.IsTransactionGranted
        internal bool IsTransactionGranted(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId)) return false;
            return LoadGrantedTransactions().ids.Contains(transactionId);
        }

        // RID 7208: PendingIAPHandler.MarkTransactionGranted
        internal void MarkTransactionGranted(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId)) return;
            var ledger = LoadGrantedTransactions();
            if (ledger.ids.Contains(transactionId)) return;
            ledger.ids.Add(transactionId);
            if (ledger.ids.Count > 512) ledger.ids.RemoveAt(0);
            string payload = JsonUtility.ToJson(ledger);
            PlayerPrefs.SetString(GrantedTransactionsKey, payload);
            PlayerPrefs.SetString(GrantedTransactionsKey + ".mirror", payload);
            PlayerPrefs.Save();
        }

        // RID 7203: PendingIAPHandler.CanProcessInCurrentScene
        internal bool CanProcessPendingIapInCurrentScene => HomeUnlocked && !playing;

        // RID 7196 / 7198: HasProcessableProducts & PendingProductCount
        internal int PendingIapCount => LoadPendingIapQueue().items.Count;

        internal bool HasPendingIapReward
        {
            get
            {
                var q = LoadPendingIapQueue();
                for (int i = 0; i < q.items.Count; i++)
                {
                    var item = q.items[i];
                    if (item == null || item.deferred) continue;
                    if (!string.IsNullOrWhiteSpace(item.transactionId) && IsTransactionGranted(item.transactionId)) continue;
                    return true;
                }
                return false;
            }
        }

        internal PendingIapRecord PeekPendingIapReward()
        {
            var q = LoadPendingIapQueue();
            for (int i = 0; i < q.items.Count; i++)
            {
                var item = q.items[i];
                if (item != null && !item.deferred &&
                    (string.IsNullOrWhiteSpace(item.transactionId) || !IsTransactionGranted(item.transactionId)))
                    return item;
            }
            return null;
        }

        // RID 7204: PendingIAPHandler.AddPendingProduct (multi-item queue + transactionId dedup + PlayGames auto-prizes)
        internal bool QueuePendingIapReward(string productId, string receiptLabel, Prize[] prizes,
            int offerIndex = -1, int choice = 0, string transactionId = null)
        {
            if (!string.IsNullOrWhiteSpace(transactionId) && IsTransactionGranted(transactionId))
                return false;
            if ((prizes == null || prizes.Length == 0) && TryCreatePlayGamesProfileReward(productId, out var pgPrize))
                prizes = new[] { pgPrize };
            prizes ??= Array.Empty<Prize>();

            var queue = LoadPendingIapQueue();
            if (!string.IsNullOrWhiteSpace(transactionId) &&
                queue.items.Exists(x => x != null && string.Equals(x.transactionId, transactionId, StringComparison.Ordinal)))
                return false;

            var types = new int[prizes.Length];
            var amounts = new int[prizes.Length];
            for (int i = 0; i < prizes.Length; i++)
            {
                types[i] = prizes[i].Type;
                amounts[i] = prizes[i].Amount;
            }
            queue.items.Add(new PendingIapRecord
            {
                transactionId = transactionId ?? "",
                productId = productId ?? "",
                receiptLabel = receiptLabel ?? (IsPlayGamesRewardProduct(productId) ? "Play Games reward restored" : "Purchase restored"),
                offerIndex = offerIndex,
                choice = choice,
                prizeTypes = types,
                prizeAmounts = amounts,
                deferred = false
            });
            SavePendingIapQueue(queue);
            return true;
        }

        // RID 7224: PendingIAPHandler.DeferPendingProduct
        internal bool DeferPendingIapReward(string productId)
        {
            var queue = LoadPendingIapQueue();
            int idx = queue.items.FindIndex(x => x != null && !x.deferred &&
                string.Equals(x.productId, productId, StringComparison.Ordinal));
            if (idx < 0) return false;
            queue.items[idx].deferred = true;
            SavePendingIapQueue(queue);
            return true;
        }

        internal void ResumeDeferredPendingIapRewards()
        {
            var queue = LoadPendingIapQueue();
            bool changed = false;
            foreach (var item in queue.items)
            {
                if (item != null && item.deferred) { item.deferred = false; changed = true; }
            }
            if (changed) SavePendingIapQueue(queue);
        }

        // RID 7212 / 7220 / 7222: processes the next ready pending product atomically with transactionId dedup.
        internal bool ClaimPendingIapReward(out string summary)
        {
            summary = null;
            var queue = LoadPendingIapQueue();
            int readyIdx = -1;
            for (int i = 0; i < queue.items.Count; i++)
            {
                var cand = queue.items[i];
                if (cand == null) continue;
                if (!string.IsNullOrWhiteSpace(cand.transactionId) && IsTransactionGranted(cand.transactionId))
                {
                    queue.items.RemoveAt(i--);
                    SavePendingIapQueue(queue);
                    continue;
                }
                if (cand.deferred) continue;
                readyIdx = i;
                break;
            }
            if (readyIdx < 0) return false;

            var rec = queue.items[readyIdx];
            if (!string.IsNullOrWhiteSpace(rec.transactionId))
                MarkTransactionGranted(rec.transactionId);

            if (TryCreatePlayGamesProfileReward(rec.productId, out var pgPrize))
            {
                GrantPrizes(new[] { pgPrize }, savePacks: false);
            }
            else
            {
                int count = Math.Min(rec.prizeTypes?.Length ?? 0, rec.prizeAmounts?.Length ?? 0);
                if (count > 0)
                {
                    var prizes = new Prize[count];
                    for (int i = 0; i < count; i++) prizes[i] = new Prize(rec.prizeTypes[i], rec.prizeAmounts[i]);
                    GrantPrizes(prizes, savePacks: false);
                }
            }
            if (rec.offerIndex == 0 && Live != null) { Live.offers |= 1; Live.isStarterClaimed = true; }
            if (rec.offerIndex == 1 && Live != null) Live.offers |= 2;
            if (rec.offerIndex == 2 && Live != null) { Live.offers |= 4; Live.isSpeedUpPackClaimed = true; }
            if (rec.offerIndex == 100 && season != null)
            {
                season.premium = true;
                SavePass();
            }
            if (!IsPlayGamesRewardProduct(rec.productId))
                RecordIapPurchaseProfile(rec.productId);

            summary = rec.receiptLabel;
            if (Live != null) Live.receipt = summary;
            queue.items.RemoveAt(readyIdx);
            SavePendingIapQueue(queue);
            SaveEvents();
            return true;
        }

        // Exact 0.68 UserProfile.AddIapProfile (RID 6942): tracks payer status & purchase timestamps.
        internal IapProfileRecord GetIapProfile()
        {
            foreach (var key in new[] { IapProfileKey, IapProfileKey + ".mirror" })
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                string raw = PlayerPrefs.GetString(key, "");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "{}") continue;
                try
                {
                    var p = JsonUtility.FromJson<IapProfileRecord>(raw);
                    if (p != null)
                    {
                        p.products ??= new List<string>();
                        if (key != IapProfileKey) { PlayerPrefs.SetString(IapProfileKey, raw); PlayerPrefs.Save(); }
                        return p;
                    }
                }
                catch (ArgumentException) { }
            }
            return new IapProfileRecord();
        }

        internal bool IsIapPayer => GetIapProfile().isPayer;
        internal int IapPurchaseCount => GetIapProfile().purchaseCount;

        internal void RecordIapPurchaseProfile(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId)) return;
            var profile = GetIapProfile();
            string nowIso = EventUtc.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            profile.isPayer = true;
            profile.purchaseCount++;
            if (string.IsNullOrEmpty(profile.firstPurchaseUtc)) profile.firstPurchaseUtc = nowIso;
            profile.lastPurchaseUtc = nowIso;
            if (!profile.products.Contains(productId)) profile.products.Add(productId);
            string payload = JsonUtility.ToJson(profile);
            PlayerPrefs.SetString(IapProfileKey, payload);
            PlayerPrefs.SetString(IapProfileKey + ".mirror", payload);
            PlayerPrefs.Save();
        }
    }
}
