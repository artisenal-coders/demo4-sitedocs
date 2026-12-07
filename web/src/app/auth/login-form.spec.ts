import { provideHttpClient } from '@angular/common/http'
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing'
import { provideZonelessChangeDetection } from '@angular/core'
import { ComponentFixture, TestBed } from '@angular/core/testing'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { AuthService } from '../core/auth'
import { LoginForm } from './login-form'

describe('LoginForm', () => {
  let fixture: ComponentFixture<LoginForm>
  let http: HttpTestingController
  let el: HTMLElement

  const type = (selector: string, value: string) => {
    const input = el.querySelector<HTMLInputElement>(selector)!
    input.value = value
    input.dispatchEvent(new Event('input'))
  }
  const submit = async () => {
    el.querySelector('form')!.dispatchEvent(new Event('submit'))
    await fixture.whenStable()
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()]
    })
    fixture = TestBed.createComponent(LoginForm)
    http = TestBed.inject(HttpTestingController)
    el = fixture.nativeElement
    await fixture.whenStable()
  })

  afterEach(() => http.verify())

  it('asks for both fields before it calls the server', async () => {
    await submit()
    expect(el.querySelector('#login-error')!.textContent).toContain('Enter your username and password.')
    http.expectNone('/api/auth/login')
  })

  it('shows the server error, ties it to the inputs and clears the password', async () => {
    type('#login-user', 'demo4')
    type('#login-password', 'wrong')
    await submit()

    http.expectOne('/api/auth/login').flush({ title: 'Wrong username or password.' }, { status: 401, statusText: 'Unauthorized' })
    await fixture.whenStable()

    expect(el.querySelector('#login-error')!.textContent).toContain('Wrong username or password.')
    expect(el.querySelector('#login-user')!.getAttribute('aria-describedby')).toBe('login-error')
    expect(el.querySelector<HTMLInputElement>('#login-password')!.value).toBe('')
    expect(el.querySelector<HTMLInputElement>('#login-user')!.value).toBe('demo4')
  })

  it('signs in on success', async () => {
    type('#login-user', ' demo4 ')
    type('#login-password', 'pw')
    await submit()

    const req = http.expectOne('/api/auth/login')
    expect(req.request.body).toEqual({ username: 'demo4', password: 'pw' })
    req.flush({ username: 'demo4' })
    expect(TestBed.inject(AuthService).state()).toBe('signed-in')
  })
})
