// [M3] Otomatik test adımı (host, "11c2"): sisi zorla aç → (düdüksüz geçiş tehlikesi yalnız LOG) → el sis düdüğünün yanına ışınlan,
// kola bakıp [E] basılı tut → düdük ötmeli → posta gemisi geçene dek çevir → gemi GEÇMELİ. Sonra sis kapanır.
using System.Collections;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator FogHornTest()
        {
            Step("11c2 host: sisli gece — el sis düdüğü [E] çevir, posta gemisi geçmeli");
            var fm = FogManager.Instance; var nm = NightManager.Instance;
            var horn = fm != null ? fm.Horn : null;
            if (fm == null || horn == null || nm == null) { Fail($"sis sistemi yok (FogManager {fm != null}, düdük {horn != null})"); yield break; }
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;
            var spot = horn.transform.Find("Visual/PlayerSpot");
            Vector3 stand = spot != null ? spot.position + Vector3.up * 0.1f : horn.transform.position + horn.transform.right * 1.2f;
            Me.TeleportServer(stand, Quaternion.LookRotation(Fener.Core.FenerUtil.Flat(horn.GripPosition - stand)));
            yield return new WaitForSeconds(1.0f);

            bool mailOpen = nm.Mail != MailState.Passed && nm.Mail != MailState.Crashed;
            fm.DebugForceFogServer(true);
            yield return null;
            if (FogManager.IsFoggy) Ok($"SİS zorla açıldı (seviye {FogManager.FogLevel:F2})"); else Fail("sis açılmadı");
            if (!FogManager.HornOkForPass) Log("tehlike kontrolü: sis var + düdük çalmadı → geçiş penceresinde gemi batardı (beklenen işaret)");
            else Log("UYARI: tehlike işaretlenmedi (düdük zaten çalıyor sayılıyor?)");

            Vector3 grip = horn.GripPosition;
            for (int i = 0; i < 10; i++) { Look(grip); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            SetKeys(Key.E);
            float t = 0f, fallback = 0f; bool sounded = false, usedFallback = false;
            float limit = mailOpen ? 220f : 6f;
            while (t < limit)
            {
                Look(grip);
                t += Time.deltaTime;
                if (!sounded && FogManager.HornSoundedRecently && horn.IsCranking) { sounded = true; Ok($"SİS DÜDÜĞÜ [E] ile çalındı ({t:F1} sn, ipucu '{prompt}')"); }
                if (t > 4f && !sounded)
                {
                    if (!usedFallback) { usedFallback = true; Fail($"düdük [E] ile çalmadı (ipucu '{Me.Interactor.CurrentPrompt}', tutan {horn.Holders}) → test kancası SoundHornServer"); }
                    fallback -= Time.deltaTime;
                    if (fallback <= 0f) { fallback = 3f; fm.SoundHornServer(); }
                }
                if (mailOpen && (nm.Mail == MailState.Passed || nm.Mail == MailState.Crashed)) break;
                yield return null;
            }
            Release();
            if (sounded) yield return Shot("foghorn_crank");
            if (mailOpen)
            {
                if (nm.Mail == MailState.Passed) Ok($"SİSTE POSTA GEMİSİ düdükle geçti ({t:F0} sn çevrildi)");
                else Fail("sisli geçiş: posta gemisi geçmedi: " + nm.Mail);
            }
            else Log("posta gemisi bu adımdan önce geçmişti → yalnız düdük denendi");
            fm.DebugForceFogServer(false);
            Me.TeleportServer(back);
            yield return new WaitForSeconds(0.8f);
        }
    }
}
