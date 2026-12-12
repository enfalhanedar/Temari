using UnityEngine;

/// <summary>
/// Hareket eden zemin (ör. kayan senbei). Top üstünde dururken TemariController bu fizik adımındaki
/// yer değiştirmeyi topa ekler; böylece top platformla birlikte, itme ya da titreme olmadan taşınır.
/// Bileşen, zeminin collider'ıyla aynı objede bulunur.
/// </summary>
public interface IMovingGround
{
    /// <summary>Bu fizik adımında zeminin dünya uzayındaki yer değiştirmesi.</summary>
    Vector3 StepDelta { get; }
}
