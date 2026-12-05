using System;

namespace MolimoByLulucaGameDev
{
    public enum ItemCategory
    {
        Todos = 0,
        Armas = 1,
        Escudos = 2,
        Armaduras = 3,
        Reliquias = 4,
        Consumiveis = 5
    }

    public enum ItemRarity
    {
        Comum = 0,
        Nobre = 1,
        Sagrado = 2
    }

    public enum EquipmentSlotType
    {
        None = 0,
        Diadema = 1,
        Peitoral = 2,
        Manto = 3,
        Grevas = 4,
        ArmaPrincipal = 5,
        EscudoAncestral = 6,
        Amuleto = 7,
        Anel = 8
    }

    public enum HudStateMode
    {
        Exploracao = 0,
        Combate = 1,
        Critico = 2,
        HabilidadeDisponivel = 3,
        StaminaBaixa = 4
    }

    public enum ShopTransactionMode
    {
        Comprar = 0,
        Vender = 1
    }

    public enum ProgressBarTone
    {
        Olive = 0,
        Amber = 1,
        Clay = 2,
        Gold = 3,
        Ruby = 4
    }
}
