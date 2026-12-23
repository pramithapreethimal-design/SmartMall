
import { useCallback, useEffect, useState } from 'react'
import api from '../../services/api'

function ParkingDashboard({ admin }) {
  const [parking, setParking] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const fetchParkingSummary = useCallback(async () => {
    try {
      setError('')
      setLoading(true)

      const response = await api.get('/dashboard/parking-summary')

      setParking(response.data)
    } catch (err) {
      console.error('Parking dashboard error:', err)

      setError(
        err.response?.data?.message ||
        'Unable to load parking information. Please try again.'
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    fetchParkingSummary()
  }, [fetchParkingSummary])

  const stats = [
    {
      title: 'Total Parking Spaces',
      value: parking?.totalParkingSpaces
    },
    {
      title: 'Occupied Spaces',
      value: parking?.occupiedSpaces
    },
    {
      title: 'Available Spaces',
      value: parking?.availableSpaces
    },
    {
      title: 'Vehicles Currently Inside',
      value: 'Not Available'
    }
  ]

  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Parking Management</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Parking Manager'}.
        Monitor and manage SmartMall parking operations.
      </p>

      <div className="dashboard-actions">
        <button
          className="refresh-button"
          onClick={fetchParkingSummary}
          disabled={loading}
        >
          {loading ? 'Loading...' : 'Refresh Data'}
        </button>
      </div>

      {error && (
        <div className="error-message">
          {error}
        </div>
      )}

      <div className="dashboard-stats">
        {stats.map((stat) => (
          <div className="stat-card" key={stat.title}>
            <h3>{stat.title}</h3>
            <h2>
              {loading
                ? '...'
                : stat.value ?? '--'}
            </h2>
          </div>
        ))}
      </div>

      <h2 className="activity-heading">Parking Operations</h2>

      {!loading && parking && (
        <div className="dashboard-stats">
          <div className="stat-card">
            <h3>Total Parking Zones</h3>
            <h2>{parking.totalZones}</h2>
          </div>

          <div className="stat-card">
            <h3>Total Parking Floors</h3>
            <h2>{parking.totalFloors}</h2>
          </div>

          <div className="stat-card">
            <h3>Active Cameras</h3>
            <h2>{parking.activeCameras ?? 'Not Available'}</h2>
          </div>
        </div>
      )}

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Parking Overview</h3>
            <p>
              Monitor total parking capacity and occupancy.
            </p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Vehicle Entry & Exit</h3>
            <p>
              Monitor vehicles entering and leaving the mall.
              Automatic session tracking is not yet implemented.
            </p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Parking Reports</h3>
            <p>
              Review parking activity and operational reports.
            </p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default ParkingDashboard
