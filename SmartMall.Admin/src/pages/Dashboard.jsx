
import { useEffect, useState } from 'react'
import api from '../services/api'

function Dashboard({ admin }) {
  const [summary, setSummary] = useState(null)
  const [activities, setActivities] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    const loadDashboard = async () => {
      try {
        const [summaryResponse, activityResponse] =
          await Promise.all([
            api.get('/dashboard/summary'),
            api.get('/dashboard/recent-activities')
          ])

        setSummary(summaryResponse.data)
        setActivities(activityResponse.data)
      } catch (err) {
        if (err.response?.status === 401) {
          setError('Your session has expired. Please log in again.')
        } else if (err.response?.status === 403) {
          setError('You do not have permission to view the dashboard.')
        } else {
          setError(
            err.response?.data?.message ||
            'Unable to load dashboard data.'
          )
        }
      } finally {
        setLoading(false)
      }
    }

    loadDashboard()
  }, [])

  if (loading) {
    return (
      <div className="dashboard-message">
        Loading dashboard...
      </div>
    )
  }

  if (error) {
    return (
      <div className="dashboard-content">
        <div className="dashboard-error">{error}</div>
      </div>
    )
  }

  return (
    <main className="dashboard-content">
      <h1 className="dashboard-title">Dashboard</h1>

      <p className="dashboard-subtitle">
        Welcome back, {admin?.fullName || 'Administrator'}.
        Here's your SmartMall administration overview.
      </p>

      <div className="dashboard-stats">
        <div className="stat-card">
          <h3>Total Admins</h3>
          <h2>{summary?.totalAdmins ?? 0}</h2>
        </div>

        <div className="stat-card">
          <h3>Active Admins</h3>
          <h2>{summary?.activeAdmins ?? 0}</h2>
        </div>

        <div className="stat-card">
          <h3>Deactivated Admins</h3>
          <h2>{summary?.deactivatedAdmins ?? 0}</h2>
        </div>

        <div className="stat-card">
          <h3>Total Roles</h3>
          <h2>{summary?.totalRoles ?? 0}</h2>
        </div>

        <div className="stat-card">
          <h3>Total Audit Logs</h3>
          <h2>{summary?.totalAuditLogs ?? 0}</h2>
        </div>
      </div>

      <h2 className="activity-heading">Recent Activities</h2>

      {activities.length === 0 ? (
        <p>No recent activities found.</p>
      ) : (
        <div className="activity-list">
          {activities.map((activity) => (
            <div className="activity-card" key={activity.id}>
              <strong>
                {activity.adminName || 'Unknown Admin'}
              </strong>

              <p>
                {activity.action} — {activity.entityType}
              </p>

              <small>
                {new Date(activity.createdAt).toLocaleString()}
              </small>
            </div>
          ))}
        </div>
      )}
    </main>
  )
}

export default Dashboard
