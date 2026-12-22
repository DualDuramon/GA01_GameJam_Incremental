using System;
using UnityEngine;

/// <summary>
/// 경험치 구슬 소·중·대의 값과 프리팹. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "ExperienceOrbData", menuName = "Data/Experience Orb Data")]
public class ExperienceOrbData : ScriptableObject
{
    [SerializeField] private OrbDefinition _small;
    [SerializeField] private OrbDefinition _medium;
    [SerializeField] private OrbDefinition _large;

    public OrbDefinition Small => _small;
    public OrbDefinition Medium => _medium;
    public OrbDefinition Large => _large;

    /// <summary>
    /// 구슬 한 종류의 정의.
    /// </summary>
    [Serializable]
    public struct OrbDefinition
    {
        [Tooltip("도착할 때 주는 경험치. 획득 배율을 곱하기 전 값이다.")]
        [SerializeField] private double _value;
        [SerializeField] private ExperienceOrb _prefab;

        public double Value => _value;
        public ExperienceOrb Prefab => _prefab;
    }
}
