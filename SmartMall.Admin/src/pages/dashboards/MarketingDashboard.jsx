
function MarketingDashboard({ admin }) {
  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Marketing Dashboard</h1>

      <p className="dashboard-subtitle">
        Welcome, {admin?.fullName || 'Marketing Manager'}.
        Manage SmartMall promotions and marketing activities.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>Total Promotions</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Active Promotions</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Expired Promotions</h3>
          <h2>--</h2>
        </div>

        <div className="stat-card">
          <h3>Promotion Engagement</h3>
          <h2>--</h2>
        </div>
      </div>

      <h2 className="activity-heading">Marketing Operations</h2>

      <div className="shops-grid">
        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Promotion Management</h3>
            <p>Create and manage mall promotions.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Campaign Management</h3>
            <p>Organise and monitor marketing campaigns.</p>
          </div>
        </div>

        <div className="shop-card">
          <div className="shop-card-content">
            <h3>Marketing Reports</h3>
            <p>Review promotion performance and engagement.</p>
          </div>
        </div>
      </div>
    </main>
  )
}

export default MarketingDashboard
