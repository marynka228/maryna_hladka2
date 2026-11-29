using Microsoft.Extensions.Logging;
#if ANDROID
using AndroidX.Biometric;
using AndroidX.Core.Content;
#elif IOS || MACCATALYST
using LocalAuthentication;
#elif WINDOWS
using Windows.Security.Credentials.UI;
#endif

namespace maryna_hladka2.Services
{
    public class BiometricService : IBiometricService
    {
        private readonly ILogger<BiometricService> _logger;

        public BiometricService(ILogger<BiometricService> logger) => _logger = logger;

#if ANDROID
        public Task<bool> IsAvailableAsync()
        {
            try
            {
                var manager = BiometricManager.From(Platform.AppContext);
                var status = manager.CanAuthenticate(BiometricManager.Authenticators.BiometricStrong);
                _logger.LogDebug("Статус біометрії Android: {Status}", status);
                return Task.FromResult(status == BiometricManager.BiometricSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося перевірити доступність біометрії");
                return Task.FromResult(false);
            }
        }

        public Task<bool> AuthenticateAsync(string title, string reason)
        {
            return MainThread.InvokeOnMainThreadAsync(() =>
            {
                var tcs = new TaskCompletionSource<bool>();
                try
                {
                    if (Platform.CurrentActivity is not AndroidX.Fragment.App.FragmentActivity activity)
                    {
                        _logger.LogWarning("Поточна Activity не підтримує BiometricPrompt");
                        tcs.TrySetResult(false);
                        return tcs.Task;
                    }

                    var prompt = new BiometricPrompt(activity, ContextCompat.GetMainExecutor(activity), new Callback(tcs, _logger));
                    var info = new BiometricPrompt.PromptInfo.Builder()
                        .SetTitle(title)
                        .SetSubtitle(reason)
                        .SetNegativeButtonText("Скасувати")
                        .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricStrong)
                        .Build();

                    prompt.Authenticate(info);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Помилка під час біометричної автентифікації");
                    tcs.TrySetResult(false);
                }
                return tcs.Task;
            });
        }

        private sealed class Callback : BiometricPrompt.AuthenticationCallback
        {
            private readonly TaskCompletionSource<bool> _tcs;
            private readonly ILogger _logger;

            public Callback(TaskCompletionSource<bool> tcs, ILogger logger)
            {
                _tcs = tcs;
                _logger = logger;
            }

            public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result)
            {
                base.OnAuthenticationSucceeded(result);
                _tcs.TrySetResult(true);
            }

            public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence errString)
            {
                base.OnAuthenticationError(errorCode, errString);
                _logger.LogInformation("Біометрію скасовано або заблоковано, код {Code}", errorCode);
                _tcs.TrySetResult(false);
            }
            // OnAuthenticationFailed (палець не розпізнано) не завершує запит: система дозволяє нову спробу
        }

#elif IOS || MACCATALYST
        public Task<bool> IsAvailableAsync()
        {
            using var context = new LAContext();
            var ok = context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, out _);
            return Task.FromResult(ok);
        }

        public async Task<bool> AuthenticateAsync(string title, string reason)
        {
            try
            {
                using var context = new LAContext { LocalizedCancelTitle = "Скасувати" };
                var result = await context.EvaluatePolicyAsync(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, reason);
                return result.Item1;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Біометрична автентифікація iOS не вдалася");
                return false;
            }
        }

#elif WINDOWS
        // Windows Hello. Для unpackaged-збірки може знадобитися вікно-власник, тому для перевірки
        // біометрії краще використовувати Android або iOS.
        public async Task<bool> IsAvailableAsync()
        {
            try
            {
                return await UserConsentVerifier.CheckAvailabilityAsync() == UserConsentVerifierAvailability.Available;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Windows Hello недоступний");
                return false;
            }
        }

        public async Task<bool> AuthenticateAsync(string title, string reason)
        {
            try
            {
                return await UserConsentVerifier.RequestVerificationAsync(reason) == UserConsentVerificationResult.Verified;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Windows Hello: запит не вдався");
                return false;
            }
        }

#else
        public Task<bool> IsAvailableAsync() => Task.FromResult(false);
        public Task<bool> AuthenticateAsync(string title, string reason) => Task.FromResult(false);
#endif
    }
}
