/// <summary>
/// Implemented by components capable of receiving combat damage.
/// </summary>
public interface IDamagable
{
	/// <summary>
	/// Processes an incoming combat damage packet.
	/// </summary>
	void TakeDamage(DamageData damageData);
}
