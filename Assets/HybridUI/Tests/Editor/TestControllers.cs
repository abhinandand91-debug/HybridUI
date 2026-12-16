using HybridUI.Core;

namespace HybridUI.Tests
{
    internal sealed class ShopData
    {
        public int Price;
    }

    internal sealed class ShopScreen : IUIController<ShopData, UINone>
    {
    }

    internal sealed class ConfirmDialog : IUIController<string, bool>
    {
    }

    internal sealed class MenuScreen : IUIController<UINone, UINone>
    {
    }

    // Counts factory calls so tests can prove registration and validation never create controllers.
    internal sealed class FactoryCounter
    {
        public int Calls { get; private set; }

        public ShopScreen CreateShop()
        {
            Calls++;
            return new ShopScreen();
        }

        public ConfirmDialog CreateConfirm()
        {
            Calls++;
            return new ConfirmDialog();
        }

        public MenuScreen CreateMenu()
        {
            Calls++;
            return new MenuScreen();
        }
    }
}
