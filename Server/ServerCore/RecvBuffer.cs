using System;
using System.Collections.Generic;
using System.Text;

namespace ServerCore
{
	// TCP 스트림이라 패킷이 쪼개져서 올 수 있어서, 완전한 패킷 올 때까지 버퍼에 쌓아두려고 만들었습니다.
	public class RecvBuffer
	{
		// [r][][w][][][][][][][]
		// ArraySegment = 배열 슬라이스 (복사 없이 구간만 가리킴). struct라 GC 부담 없음.
		ArraySegment<byte> _buffer;

		// _readPos/_writePos 두 커서로 관리.둘 사이 간격 = 처리 안 된 데이터(DataSize)
		int _readPos;
		int _writePos;

		public RecvBuffer(int bufferSize)
		{
			_buffer = new ArraySegment<byte>(new byte[bufferSize], 0, bufferSize);
		}

		// DataSize = 쓰기는 했지만 완전히 안 읽힌 데이터(둘 사이 간격), = _readPos/_writePos 두 커서로 관리
		public int DataSize { get { return _writePos - _readPos; } }

		// FreeSize = 더 받을 수 있는 빈 공간 (버퍼 전체 - writePos)
		public int FreeSize { get { return _buffer.Count - _writePos; } }

		public ArraySegment<byte> ReadSegment
		{
			get { return new ArraySegment<byte>(_buffer.Array, _buffer.Offset + _readPos, DataSize); }
		}

		public ArraySegment<byte> WriteSegment
		{
			get { return new ArraySegment<byte>(_buffer.Array, _buffer.Offset + _writePos, FreeSize); }
		}

		// DataSize == 0이면 커서 리셋, 아니면 미처리 데이터 맨 앞으로 Array.Copy
		public void Clean()
		{
			int dataSize = DataSize;
			
			if (dataSize == 0)
			{
				// 남은 데이터가 없으면 복사하지 않고 커서 위치만 리셋
				_readPos = _writePos = 0;
			}
			else
			{
				// 남은 찌끄레기가 있으면 시작 위치로 복사
				// Array.Copy(from배열, from시작, to배열, to시작, 길이) 순서
				Array.Copy(_buffer.Array, _buffer.Offset + _readPos, _buffer.Array, _buffer.Offset, dataSize);
				_readPos = 0;
				_writePos = dataSize;
			}
		}

		public bool OnRead(int numOfBytes)
		{
			// Read / Write에 검증 추가: 버퍼 오버플로우 방지용 false 리턴
			if (numOfBytes > DataSize)
				return false;

			_readPos += numOfBytes;

			return true;
		}

		public bool OnWrite(int numOfBytes)
		{
			// Read / Write에 검증 추가: 버퍼 오버플로우 방지용 false 리턴
			if (numOfBytes > FreeSize)
				return false;

			_writePos += numOfBytes;

			return true;
		}
	}
}
