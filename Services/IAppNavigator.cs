namespace maryna_hladka2.Services
{
    // Перемикає кореневу сторінку між екраном входу та основним Shell
    public interface IAppNavigator
    {
        Page CreateLoginPage();
        void ShowLogin();
        void ShowMain();
    }
}
