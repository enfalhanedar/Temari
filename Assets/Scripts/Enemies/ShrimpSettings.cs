using UnityEngine;

/// <summary>
/// Kaçan karidesin ayarlarý.
/// Oluþturmak için: Project'te sað týk > Create > Temari > Shrimp Settings
/// </summary>
[CreateAssetMenu(fileName = "ShrimpSettings", menuName = "Temari/Shrimp Settings")]
public class ShrimpSettings : ScriptableObject
{
    [Tooltip("Kaçýþ hýzý (m/s). GDD: 6")]
    public float moveSpeed = 6f;
    [Tooltip("Temari bu mesafeden yakýna gelince kaçmaya baþlar (m).")]
    public float fleeRadius = 6f;
    [Tooltip("Önünde bu kadar ileriye bakar: duvar var mý, zemin bitiyor mu (m).")]
    public float edgeCheckDistance = 0.75f;
    [Tooltip("Zemin aramak için aþaðý doðru bakýlan mesafe (m).")]
    public float groundCheckDepth = 1.5f;
}