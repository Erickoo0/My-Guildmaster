/// <summary>
/// Implemented by components capable of receiving combat damage.
/// </summary>
public interface IDamagable
{
	void TakeDamage(DamageData damageData);
}
