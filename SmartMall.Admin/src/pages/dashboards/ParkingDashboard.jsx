
function ParkingDashboard({ admin }) {
  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Parking Management</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Parking Manager'}.
        Monitor and manage SmartMall parking operations.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>Total Parking Spaces</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Occupied Spaces</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Available Spaces</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Vehicles Currently Inside</h3>
          <h2>--</h2>
        </div>
      </div>

      <h2 className="activity-heading">Parking Operations</h2>

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Parking Overview</h3>
            <p>Monitor total parking capacity and occupancy.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Vehicle Entry & Exit</h3>
            <p>Monitor vehicles entering and leaving the mall.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Parking Reports</h3>
            <p>Review parking activity and operational reports.</p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default ParkingDashboard
