
function MallManagerDashboard({ admin }) {
  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Mall Manager Dashboard</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Mall Manager'}.
        Manage SmartMall's daily operations.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>Total Shops</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Dining Outlets</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Entertainment Facilities</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Operational Issues</h3>
          <h2>--</h2>
        </div>
      </div>

      <h2 className="activity-heading">Mall Operations</h2>

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Shops Management</h3>
            <p>Manage mall shops and store information.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Dining Management</h3>
            <p>Manage restaurants and food outlets.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Entertainment Management</h3>
            <p>Manage entertainment facilities and activities.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Facilities Management</h3>
            <p>Oversee mall facilities and daily operations.</p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default MallManagerDashboard
