namespace Wire.Source;

// timedevent.h (Source SDK 2013 client)

// This class triggers events at a specified rate. Just call NextEvent() and do an event until it
// returns false. For example, if you want to spawn particles 10 times per second, do this:
// pTimer->SetRate(10);
// float tempDelta = fTimeDelta;
// while(pTimer->NextEvent(tempDelta))
//		spawn a particle
public sealed class TimedEvent
{
	float m_TimeBetweenEvents;
	float m_fNextEvent;	// When the next event should be triggered.

	public TimedEvent()
	{
		m_TimeBetweenEvents = -1;
		m_fNextEvent = 0;
	}

	// Rate is in events per second (ie: rate of 15 will trigger 15 events per second).
	public void Init( float rate )
	{
		m_TimeBetweenEvents = 1.0f / rate;
		m_fNextEvent = 0;
	}

	public void ResetRate( float rate )
	{
		m_TimeBetweenEvents = 1.0f / rate;
	}

	public bool NextEvent( ref float curDelta )
	{
		// If this goes off, you didn't call Init().
		// Assert( m_TimeBetweenEvents != -1 ); (S&box whitelist has no Debug.Assert)

		if ( curDelta >= m_fNextEvent )
		{
			curDelta -= m_fNextEvent;

			m_fNextEvent = m_TimeBetweenEvents;
			return true;
		}
		else
		{
			m_fNextEvent -= curDelta;
			return false;
		}
	}
}
