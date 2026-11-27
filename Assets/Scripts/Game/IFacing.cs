using UnityEngine;

/// <summary>Yüzünün baktığı yönü bilen karakterler (pirinç kümeleri yüzü kapatmasın diye).</summary>
public interface IFacing
{
    /// <summary>Yüzün baktığı dünya yönü.</summary>
    Vector3 FaceDirection { get; }
}
