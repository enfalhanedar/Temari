using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Yalnız testler için: başka bir objeye referans veren bir proje bileşeni. Objeye eklenebilmesi için editör
    /// olmayan bir derlemededir (Temari.Tests.Support); UNITY_INCLUDE_TESTS koşulu yüzünden player build'e girmez.
    /// </summary>
    public class TestReferenceHolder : MonoBehaviour
    {
        public GameObject target;
    }
}
