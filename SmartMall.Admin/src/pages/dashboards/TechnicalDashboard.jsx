
function TechnicalDashboard({ admin }) {
  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Technical Operations</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Technical Officer'}.
        Monitor SmartMall technical systems and infrastructure.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>System Status</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Active Services</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>System Alerts</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Pending Issues</h3>
          <h2>--</h2>
        </div>
      </div>

      <h2 className="activity-heading">Technical Management</h2>

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>System Monitoring</h3>
            <p>Monitor application and infrastructure health.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Map Management</h3>
            <p>Manage mall maps and navigation information.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Technical Reports</h3>
            <p>Review system activity and technical issues.</p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default TechnicalDashboard
