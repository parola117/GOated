using System;
using System.Collections;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace BeachPleaseGo.AR
{
    /// <summary>
    /// Thin wrapper over ARCore Cloud Anchors (host = save a place in Google's cloud,
    /// resolve = find that place again on any phone).
    /// Needs Keyless auth + Cloud Anchors enabled (menu BeachPleaseGO > 1. Configurează ARCore).
    /// </summary>
    public class CloudAnchorService : MonoBehaviour
    {
        /// <summary>Keyless auth allows up to 365 days.</summary>
        public const int TtlDays = 365;

        private ARAnchorManager _anchorManager;

        public ARAnchorManager AnchorManager
        {
            get
            {
                if (_anchorManager == null)
                {
                    _anchorManager = FindFirstObjectByType<ARAnchorManager>();
                }

                return _anchorManager;
            }
        }

        public FeatureMapQuality EstimateQuality(Transform cameraTransform)
        {
            if (AnchorManager == null || cameraTransform == null)
            {
                return FeatureMapQuality.Insufficient;
            }

            return AnchorManager.EstimateFeatureMapQualityForHosting(
                new Pose(cameraTransform.position, cameraTransform.rotation));
        }

        /// <param name="done">(success, cloudAnchorId, state)</param>
        public IEnumerator Host(ARAnchor anchor, float timeoutSeconds, Action<bool, string, CloudAnchorState> done)
        {
            var promise = AnchorManager.HostCloudAnchorAsync(anchor, TtlDays);
            var started = Time.time;
            while (promise.State == PromiseState.Pending)
            {
                if (Time.time - started > timeoutSeconds)
                {
                    promise.Cancel();
                    done(false, null, CloudAnchorState.ErrorHostingServiceUnavailable);
                    yield break;
                }

                yield return null;
            }

            var result = promise.Result;
            if (promise.State == PromiseState.Cancelled || result == null)
            {
                done(false, null, CloudAnchorState.ErrorInternal);
                yield break;
            }

            done(result.CloudAnchorState == CloudAnchorState.Success, result.CloudAnchorId, result.CloudAnchorState);
        }

        /// <summary>
        /// Keeps trying until found, an error happens, or <paramref name="shouldStop"/> returns true.
        /// </summary>
        /// <param name="done">(anchor or null, state)</param>
        public IEnumerator Resolve(string cloudAnchorId, Func<bool> shouldStop, Action<ARCloudAnchor, CloudAnchorState> done)
        {
            var promise = AnchorManager.ResolveCloudAnchorAsync(cloudAnchorId);
            while (promise.State == PromiseState.Pending)
            {
                if (shouldStop != null && shouldStop())
                {
                    promise.Cancel();
                    yield break;
                }

                yield return null;
            }

            var result = promise.Result;
            if (promise.State == PromiseState.Cancelled || result == null)
            {
                done(null, CloudAnchorState.ErrorInternal);
                yield break;
            }

            done(result.CloudAnchorState == CloudAnchorState.Success ? result.Anchor : null, result.CloudAnchorState);
        }

        /// <summary>Human-readable (Romanian) explanation for the team, shown on screen.</summary>
        public static string Explain(CloudAnchorState state)
        {
            switch (state)
            {
                case CloudAnchorState.Success:
                    return "Gata!";
                case CloudAnchorState.ErrorNotAuthorized:
                    return "Neautorizat: verifică în Google Cloud clientul OAuth Android (package com.goated.beachpleasego + SHA-1 al laptopului care a făcut build-ul) și că ARCore API e activat.";
                case CloudAnchorState.ErrorResourceExhausted:
                    return "Limita de cereri Google a fost depășită. Mai încearcă peste un minut.";
                case CloudAnchorState.ErrorHostingDatasetProcessingFailed:
                    return "Google nu a putut procesa scanarea. Mai scanează scena din mai multe unghiuri și încearcă din nou.";
                case CloudAnchorState.ErrorResolvingCloudIdNotFound:
                    return "Anchor ID-ul nu există (sau a expirat). Refă scanarea în AdminScan.";
                case CloudAnchorState.ErrorResolvingPackageTooOld:
                case CloudAnchorState.ErrorResolvingPackageTooNew:
                    return "Versiune ARCore incompatibilă: actualizează Google Play Services for AR.";
                case CloudAnchorState.ErrorHostingServiceUnavailable:
                    return "Serviciul Google nu răspunde. Verifică internetul (hotspot) și încearcă din nou.";
                default:
                    return $"Eroare ({state}). Verifică internetul și încearcă din nou.";
            }
        }
    }
}
