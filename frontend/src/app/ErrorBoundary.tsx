import { Component, type ErrorInfo, type ReactNode } from 'react'
import { ErrServer } from '@/shared/ui/ErrorScreens'
import { ApiError } from '@/shared/api/errors'

type Props = { children: ReactNode }
type State = { error: unknown }

/** Last-resort boundary: shows the 500 screen with an incident code instead of a blank page. */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { error: null }

  static getDerivedStateFromError(error: unknown): State {
    return { error }
  }

  componentDidCatch(error: unknown, info: ErrorInfo): void {
    console.error('Unhandled render error', error, info.componentStack)
  }

  render() {
    if (this.state.error) {
      const traceId = this.state.error instanceof ApiError ? this.state.error.traceId : undefined
      return <ErrServer traceId={traceId} onRetry={() => this.setState({ error: null })} />
    }
    return this.props.children
  }
}
