namespace MolimoByLulucaGameDev
{
    public enum UIAudioCategory
    {
        Buttons = 0,
        Navigation = 1,
        Menus = 2,
        HUD = 3,
        Inventory = 4,
        Equipment = 5,
        Shop = 6,
        WorldMap = 7,
        LoadingScreen = 8,
        TransitionCanvas = 9
    }

    public enum UISoundId
    {
        // A. Botões e Navegação
        UI_Button_Hover = 0,
        UI_Button_Click = 1,
        UI_Button_Selected = 2,
        UI_Button_Disabled = 3,
        UI_Back = 4,
        UI_Confirm = 5,
        UI_Cancel = 6,

        // B. Menus
        UI_Menu_Open = 10,
        UI_Menu_Close = 11,
        UI_Tab_Switch = 12,
        UI_Panel_Open = 13,
        UI_Panel_Close = 14,
        UI_Notification = 15,

        // C. HUD
        UI_Health_Low = 20,
        UI_Health_Restored = 21,
        UI_Stamina_Low = 22,
        UI_Stamina_Restored = 23,
        UI_Special_Charge_Increment = 24,
        UI_Special_Ready = 25,

        // D. Inventário e Equipamento
        UI_Inventory_Open = 30,
        UI_Inventory_Close = 31,
        UI_Item_Select = 32,
        UI_Item_Pickup = 33,
        UI_Item_Use = 34,
        UI_Item_Reject = 35,
        UI_Item_Equip = 36,
        UI_Item_Unequip = 37,
        UI_Equipment_Change = 38,

        // E. Loja
        UI_Shop_Open = 40,
        UI_Shop_Close = 41,
        UI_Purchase = 42,
        UI_Purchase_Failed = 43,
        UI_Sell = 44,
        UI_Currency_Update = 45,

        // F. Mapa
        UI_Map_Open = 50,
        UI_Map_Close = 51,
        UI_Map_Move = 52,
        UI_Map_Region_Select = 53,
        UI_Map_Marker_Select = 54,
        UI_Map_Objective_Update = 55,

        // G. Loading Screen
        UI_Loading_Start = 60,
        UI_Loading_Complete = 61,

        // H. Transition Canvas — The Veins
        UI_Transition_Close_Start = 70,
        UI_Transition_Close_Complete = 71,
        UI_Transition_Open_Start = 72,
        UI_Transition_Open_Complete = 73
    }
}
