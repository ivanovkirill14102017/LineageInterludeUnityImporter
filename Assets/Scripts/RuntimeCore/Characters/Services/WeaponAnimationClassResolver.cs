using System;
using System.Linq;
using UnityEngine;

public static class WeaponAnimationClassResolver
{
    public static L2WeaponAnimationClass Resolve(L2PlayerCharacterArchetypeAsset archetype,
        L2PlayerWeaponMode mode, int rightHandIndex, int twoHandedIndex)
    {
        var slotName = mode switch
        {
            L2PlayerWeaponMode.OneHanded => "RightHand",
            L2PlayerWeaponMode.TwoHanded => "LeftRightHand",
            _ => null
        };
        if (slotName == null)
            return L2WeaponAnimationClass.Hand;

        var variants = archetype?.Slots?
            .FirstOrDefault(slot => string.Equals(slot?.SlotName, slotName,
                StringComparison.OrdinalIgnoreCase))?.Variants;
        if (variants == null || variants.Length == 0)
            return L2WeaponAnimationClass.Hand;
        var index = slotName == "RightHand" ? rightHandIndex : twoHandedIndex;
        var selected = variants[Mathf.Clamp(index, 0, variants.Length - 1)];
        var animationClass = selected?.WeaponAnimationClass ?? L2WeaponAnimationClass.None;
        if (animationClass == L2WeaponAnimationClass.None)
            throw new InvalidOperationException(
                $"Weapon slot '{slotName}' has no animation class for item {selected?.VariantId}.");
        return animationClass;
    }
}
