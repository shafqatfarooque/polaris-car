export interface ApiErrorInfo {
  title: string;
  message: string;
  recovery: 'connection' | 'reload' | 'none';
}

export function describeApiError(status: number, body: unknown, signingIn = false): ApiErrorInfo {
  const problem =
    body && typeof body === 'object'
      ? (body as { detail?: unknown; errors?: Record<string, unknown> })
      : null;
  const detail = typeof problem?.detail === 'string' ? problem.detail.slice(0, 600) : '';
  const result = (title: string, message: string, recovery: ApiErrorInfo['recovery'] = 'none') => ({
    title,
    message,
    recovery,
  });
  if ([0, 408, 502, 503, 504].includes(status))
    return result(
      'Service unavailable',
      signingIn
        ? 'The sign-in service is temporarily unavailable. Your email and password have been kept. Check the connection and try again.'
        : 'We cannot reach the service right now. Check the connection before trying again. If you were saving, check the request first because the result has not been confirmed.',
      'connection',
    );
  if (status === 401)
    return signingIn
      ? result(
          'Unable to sign in',
          'Check your email and password. Your account may be inactive or temporarily locked.',
        )
      : result('Session expired', 'Sign in again to continue.');
  if (status === 403)
    return result(
      'Access restricted',
      detail || 'Your role or assignment does not allow this action.',
    );
  if (status === 404)
    return result(
      'Request unavailable',
      'This item could not be found, or you do not have access to it.',
    );
  if (status === 409)
    return result(
      'Request changed',
      detail ||
        'Another change was saved. Reload the latest request before making further changes.',
      'reload',
    );
  if (status === 413) return result('File too large', 'Choose a file of 20 MB or less.');
  if (status === 415)
    return result('Unsupported file', 'Choose JPG, PNG, HEIC, PDF, DOCX, XLSX, PPTX, TXT or CSV.');
  if (status === 429)
    return result(
      'Too many attempts',
      'Wait a minute before trying again. Repeated incorrect passwords may temporarily lock the account.',
    );
  if (status === 400) {
    const errors = problem?.errors
      ? Object.values(problem.errors)
          .flat()
          .filter((v): v is string => typeof v === 'string')
          .join(' ')
          .slice(0, 800)
      : '';
    return result(
      'Check your information',
      errors || detail || 'Check the required fields and try again.',
    );
  }
  return result(
    'Unable to complete the request',
    'Something went wrong. Your changes have not been confirmed. Check the request before retrying.',
  );
}
