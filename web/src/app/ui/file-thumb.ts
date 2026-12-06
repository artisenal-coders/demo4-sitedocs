import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core'
import { extension, fileKind, FileKind } from '../core/format'
import { Icon, IconName } from './icon'

const ICON: Record<FileKind, IconName> = { pdf: 'file', image: 'image', sheet: 'sheet', model: 'model', text: 'file' }

/** Placeholder thumbnail: file-type icon + extension badge. */
@Component({
  selector: 'app-file-thumb',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="thumb" [attr.data-kind]="kind()">
      <app-icon [name]="icon()" [size]="40" />
      <span class="thumb-ext">{{ ext() }}</span>
    </div>
  `
})
export class FileThumb {
  readonly fileName = input.required<string>()
  protected readonly kind = computed(() => fileKind(this.fileName()))
  protected readonly icon = computed(() => ICON[this.kind()])
  protected readonly ext = computed(() => extension(this.fileName()).slice(1).toUpperCase() || 'FILE')
}
