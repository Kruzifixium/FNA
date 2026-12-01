#region License
/* FNA - XNA4 Reimplementation for Desktop Platforms
 * Copyright 2009-2024 Ethan Lee and the MonoGame Team
 *
 * Released under the Microsoft Public License.
 * See LICENSE for details.
 */
#endregion

#region Using Statements
using System;
using Microsoft.Xna.Framework.Graphics;
#endregion

namespace Microsoft.Xna.Framework.Content
{
	internal class VertexDeclarationReader : ContentTypeReader<VertexDeclaration>
	{
		#region Protected Read Method

		protected internal override VertexDeclaration Read(
			ContentReader reader,
			VertexDeclaration existingInstance
		) {
			/* XNB v4 is used by the original Rhythm Destruction content, which was
			 * authored with XNA 3.1. Its VertexDeclaration wire format predates the
			 * XNA 4 format: element count followed by packed legacy VertexElement
			 * fields (stream:int16, offset:int16, format:byte, method:byte,
			 * usage:byte, usageIndex:byte). FNA normally reads the XNA 4 stride +
			 * elementCount + four int32 fields format, which makes these v4 model
			 * declarations look empty and prevents ModelReader from constructing a
			 * valid VertexDeclaration.
			 */
			if (reader.version < 5)
			{
				int legacyElementCount = reader.ReadInt32();
				if (legacyElementCount <= 0 || legacyElementCount > 32)
					throw new ContentLoadException("Invalid legacy XNA vertex declaration element count");
				VertexElement[] legacyElements = new VertexElement[legacyElementCount];
				int legacyVertexStride = 0;
				for (int i = 0; i < legacyElementCount; i += 1)
				{
					reader.ReadInt16(); // stream
					short offset = reader.ReadInt16();
					VertexElementFormat elementFormat = (VertexElementFormat) reader.ReadByte();
					reader.ReadByte(); // method
					VertexElementUsage elementUsage = (VertexElementUsage) reader.ReadByte();
					byte usageIndex = reader.ReadByte();
					legacyElements[i] = new VertexElement(offset, elementFormat, elementUsage, usageIndex);
					legacyVertexStride = Math.Max(legacyVertexStride, offset + LegacyElementSize(elementFormat));
				}
				return new VertexDeclaration(legacyVertexStride, legacyElements);
			}

			int vertexStride = reader.ReadInt32();
			int elementCount = reader.ReadInt32();
			VertexElement[] elements = new VertexElement[elementCount];
			for (int i = 0; i < elementCount; i += 1)
			{
				int offset = reader.ReadInt32();
				VertexElementFormat elementFormat = (VertexElementFormat) reader.ReadInt32();
				VertexElementUsage elementUsage = (VertexElementUsage) reader.ReadInt32();
				int usageIndex = reader.ReadInt32();
				elements[i] = new VertexElement(offset, elementFormat, elementUsage, usageIndex);
			}

			/* TODO: This process generates alot of duplicate VertexDeclarations
			 * which in turn complicates other systems trying to share GPU resources
			 * like DX11 vertex input layouts.
			 *
			 * We should consider caching vertex declarations here and returning
			 * previously created declarations when they are in our cache.
			 */
			return new VertexDeclaration(vertexStride, elements);
		}

		private static int LegacyElementSize(VertexElementFormat format)
		{
			return format switch
			{
				VertexElementFormat.Single => 4,
				VertexElementFormat.Vector2 => 8,
				VertexElementFormat.Vector3 => 12,
				VertexElementFormat.Vector4 => 16,
				VertexElementFormat.Color => 4,
				VertexElementFormat.Byte4 => 4,
				VertexElementFormat.Short2 => 4,
				VertexElementFormat.Short4 => 8,
				VertexElementFormat.NormalizedShort2 => 4,
				VertexElementFormat.NormalizedShort4 => 8,
				VertexElementFormat.HalfVector2 => 4,
				VertexElementFormat.HalfVector4 => 8,
				_ => 0,
			};
		}

		#endregion
	}
}

