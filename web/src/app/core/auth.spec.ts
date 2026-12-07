import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http'
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing'
import { TestBed } from '@angular/core/testing'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { AuthService, authInterceptor } from './auth'

describe('AuthService', () => {
  let auth: AuthService
  let http: HttpTestingController

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()]
    })
    auth = TestBed.inject(AuthService)
    http = TestBed.inject(HttpTestingController)
  })

  afterEach(() => http.verify())

  it('starts as checking, then signed in when the session cookie is valid', () => {
    expect(auth.state()).toBe('checking')
    auth.check()
    http.expectOne('/api/auth/session').flush({ username: 'demo4' })
    expect(auth.state()).toBe('signed-in')
    expect(auth.username()).toBe('demo4')
  })

  it('is signed out when the session check returns 401', () => {
    auth.check()
    http.expectOne('/api/auth/session').flush(null, { status: 401, statusText: 'Unauthorized' })
    expect(auth.state()).toBe('signed-out')
  })

  it('login posts the credentials and stores the user', () => {
    auth.login('demo4', 'pw').subscribe()
    const req = http.expectOne('/api/auth/login')
    expect(req.request.body).toEqual({ username: 'demo4', password: 'pw' })
    req.flush({ username: 'demo4' })
    expect(auth.username()).toBe('demo4')
  })

  it('logout clears the user', () => {
    auth.login('demo4', 'pw').subscribe()
    http.expectOne('/api/auth/login').flush({ username: 'demo4' })
    auth.logout()
    http.expectOne('/api/auth/logout').flush(null, { status: 204, statusText: 'No Content' })
    expect(auth.state()).toBe('signed-out')
  })

  it('a 401 from a data endpoint ends the session', () => {
    auth.login('demo4', 'pw').subscribe()
    http.expectOne('/api/auth/login').flush({ username: 'demo4' })

    TestBed.inject(HttpClient).get('/api/documents').subscribe({ error: () => undefined })
    http.expectOne('/api/documents').flush(null, { status: 401, statusText: 'Unauthorized' })

    expect(auth.state()).toBe('signed-out')
  })
})
