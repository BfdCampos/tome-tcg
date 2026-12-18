using System;
using UnityEngine;

public enum WizardHat { Wildflower, Ember }
public enum WizardOutfit { Meadow, Ember }

// Mount the weapon under the supplied grip, pointing along local +Y.
// The weapon owns its animation and can move its cast origin each frame.
public interface IWizardWeapon {
    Transform CastOrigin { get; }
    void Pose(float clock,float charge,float release,int colour);
}
public delegate IWizardWeapon WizardWeaponFactory(Transform grip,bool hero);

public static class WizardWeapons {
    public static IWizardWeapon Sunstone(Transform grip,bool hero)=>
        new WizardStaff(grip,hero,WizardStaff.Stone.Sunstone);
    public static IWizardWeapon Amethyst(Transform grip,bool hero)=>
        new WizardStaff(grip,hero,WizardStaff.Stone.Amethyst);
}

// A loadout describes a look, never a live Transform. Sharing a preset
// between characters still produces separate geometry and animation.
public sealed class WizardLoadout {
    public WizardHat Hat { get; }
    public WizardOutfit Outfit { get; }
    public WizardWeaponFactory Weapon { get; }

    public WizardLoadout(WizardHat hat,WizardOutfit outfit,WizardWeaponFactory weapon){
        Hat=hat;
        Outfit=outfit;
        Weapon=weapon??throw new ArgumentNullException(nameof(weapon));
    }

    public static readonly WizardLoadout Hero=
        new WizardLoadout(WizardHat.Wildflower,WizardOutfit.Meadow,WizardWeapons.Sunstone);
    public static readonly WizardLoadout Pip=
        new WizardLoadout(WizardHat.Ember,WizardOutfit.Ember,WizardWeapons.Amethyst);
}
