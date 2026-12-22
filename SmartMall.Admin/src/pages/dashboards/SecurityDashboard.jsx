
function SecurityDashboard({ admin }) {
  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Security Operations</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Security Officer'}.
        Monitor SmartMall security operations.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>Active Incidents</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Security Personnel</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Open Reports</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Security Alerts</h3>
          <h2>--</h2>
        </div>
      </div>

      <h2 className="activity-heading">Security Operations</h2>

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Incident Management</h3>
            <p>Review and manage reported security incidents.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Security Monitoring</h3>
            <p>Monitor mall security activities and alerts.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Security Reports</h3>
            <p>Review security reports and incident history.</p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default SecurityDashboard
