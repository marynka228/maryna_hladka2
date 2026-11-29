namespace maryna_hladka2.Services
{
    // Налаштування безпеки мережі.
    public static class SecurityConfig
    {
        // true: вхід через заглушку FakeAuthApi (немає справжнього сервера).
        // false: запити йдуть на ApiBaseUrl через HttpClient із перевіркою сертифіката (pinning).
        public static bool UseFakeApi => true;

        public static string ApiBaseUrl => "https://example.com";

        // SHA-256 від публічного ключа сертифіката сервера (SubjectPublicKeyInfo), у Base64.
        // Як отримати: натисніть у Налаштуваннях «Перевірити сертифікат-пінінг». Поки pin не збігається,
        // у вкладці «Журнал» з'явиться Warning з отриманим хешем, його і вставте сюди.
        public static string[] PinnedPublicKeyHashes => new[]
        {
            ""   // сюди: основний pin (і, бажано, резервний на випадок заміни сертифіката)
        };
    }
}
