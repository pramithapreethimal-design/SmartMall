
import { useCallback, useEffect, useState } from 'react'
import api from '../../services/api'

const parkingSections = [
  'Overview',
  'Floors & Zones',
  'Parking Slots',
  'ANPR Cameras',
  'Vehicles & Sessions',
  'Parking Rates',
  'Detection Events',
  'Parking Reports'
]

function ParkingDashboard({ admin }) {
  const [activeSection, setActiveSection] = useState('Overview')
  const [parking, setParking] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const fetchParkingSummary = useCallback(async () => {
    try {
      setLoading(true)
      setError('')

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

  const total = parking?.totalParkingSpaces ?? 0
  const occupied = parking?.occupiedSpaces ?? 0
  const available = parking?.availableSpaces ?? 0

  const occupancyRate = total > 0
    ? Math.round((occupied / total) * 100)
    : 0

  const stats = [
    {
      title: 'Total Parking Spaces',
      value: parking?.totalParkingSpaces,
      description: 'Total registered parking capacity',
      icon: '🅿️'
    },
    {
      title: 'Occupied Spaces',
      value: parking?.occupiedSpaces,
      description: 'Currently occupied spaces',
      icon: '🚘'
    },
    {
      title: 'Available Spaces',
      value: parking?.availableSpaces,
      description: 'Spaces currently available',
      icon: '🟢'
    },
    {
      title: 'Vehicles Currently Inside',
      value: parking?.vehiclesCurrentlyInside,
      description: 'Vehicles with active parking sessions',
      icon: '🚗'
    }
  ]

  const operations = [
    {
      title: 'Parking Floors',
      value: parking?.totalFloors,
      icon: '🏢'
    },
    {
      title: 'Parking Zones',
      value: parking?.totalZones,
      icon: '📍'
    },
    {
      title: 'Active ANPR Cameras',
      value: parking?.activeCameras,
      icon: '📷'
    }
  ]

  const sectionDescriptions = {
    'Floors & Zones': 'Manage parking floors and their associated zones.',
    'Parking Slots': 'View parking spaces and their current availability.',
    'ANPR Cameras': 'Manage entry, exit and tracking cameras.',
    'Vehicles & Sessions': 'View registered vehicles and parking sessions.',
    'Parking Rates': 'Manage parking rates and effective dates.',
    'Detection Events': 'Review vehicle detection events from ANPR cameras.',
    'Parking Reports': 'Review parking occupancy and operational reports.'
  }

  const renderOverview = () => (
    <>
      <div className="dashboard-heading-row">
        <div>
          <span className="parking-eyebrow">PARKING MANAGEMENT</span>
          <h1 className="dashboard-title">Parking Overview</h1>
          <p className="dashboard-subtitle">
            Welcome, {admin?.fullName || 'Parking Manager'}.
            Monitor SmartMall parking operations.
          </p>
        </div>

        <button
          className="refresh-button"
          onClick={fetchParkingSummary}
          disabled={loading}
        >
          {loading ? 'Refreshing...' : '↻ Refresh Data'}
        </button>
      </div>

      {error && (
        <div className="error-message">
          <span>{error}</span>
          <button onClick={fetchParkingSummary}>Try Again</button>
        </div>
      )}

      <section className="parking-section">
        <div className="parking-section-heading">
          <div>
            <h2>Parking Statistics</h2>
            <p>Current parking capacity and vehicle activity</p>
          </div>
        </div>

        <div className="dashboard-stats">
          {stats.map((stat) => (
            <div className="stat-card parking-stat-card" key={stat.title}>
              <div className="parking-stat-header">
                <span className="parking-stat-icon">{stat.icon}</span>
                <span className="parking-stat-label">{stat.title}</span>
              </div>

              <h2>
                {loading
                  ? '...'
                  : stat.value ?? '--'}
              </h2>

              <p>{stat.description}</p>
            </div>
          ))}
        </div>
      </section>

      <section className="parking-section">
        <div className="parking-section-heading">
          <div>
            <h2>Parking Occupancy</h2>
            <p>Live overview based on registered parking slots</p>
          </div>

          <span className="occupancy-percentage">
            {loading ? '--' : `${occupancyRate}%`}
          </span>
        </div>

        <div className="parking-overview-card">
          <div className="parking-progress-track">
            <div
              className="parking-progress-fill"
              style={{ width: `${loading ? 0 : occupancyRate}%` }}
            />
          </div>

          <div className="parking-occupancy-details">
            <span>
              <i className="occupancy-dot occupied-dot" />
              Occupied: {loading ? '--' : occupied}
            </span>

            <span>
              <i className="occupancy-dot available-dot" />
              Available: {loading ? '--' : available}
            </span>

            <span>
              Total capacity: {loading ? '--' : total}
            </span>
          </div>
        </div>
      </section>

      <section className="parking-section">
        <div className="parking-section-heading">
          <div>
            <h2>Parking Operations</h2>
            <p>Overview of the parking infrastructure</p>
          </div>
        </div>

        <div className="dashboard-stats parking-operations-grid">
          {operations.map((item) => (
            <div className="stat-card parking-operation-card" key={item.title}>
              <span className="parking-stat-icon">{item.icon}</span>
              <div>
                <p>{item.title}</p>
                <h2>
                  {loading ? '...' : item.value ?? '--'}
                </h2>
              </div>
            </div>
          ))}
        </div>
      </section>
    </>
  )

  const renderSection = () => {
    if (activeSection === 'Overview') {
      return renderOverview()
    }

    return (
      <div className="parking-placeholder">
        <span className="parking-eyebrow">PARKING MANAGEMENT</span>
        <h1 className="dashboard-title">{activeSection}</h1>

        <p className="dashboard-subtitle">
          {sectionDescriptions[activeSection]}
        </p>

        <div className="parking-placeholder-content">
          <div className="parking-placeholder-icon">🅿️</div>
          <h3>{activeSection} Management</h3>
          <p>
            This module is not connected yet. We will implement
            its management features and connect the relevant API
            endpoints in the next development steps.
          </p>
        </div>
      </div>
    )
  }

  return (
    <main className="dashboard-content parking-dashboard">
      <nav className="parking-navigation">
        {parkingSections.map((section) => (
          <button
            key={section}
            className={activeSection === section ? 'active' : ''}
            onClick={() => setActiveSection(section)}
          >
            {section}
          </button>
        ))}
      </nav>

      {renderSection()}
    </main>
  )
}

export default ParkingDashboard
